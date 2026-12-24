using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Adds the moon, the stars, the mist and the clock to the scene that WorldBuilder made.
public static class DayBuilder
{
    const string StarsPath = "Assets/World/Stars.asset", MistPath = "Assets/World/Mist.asset";

    public static void Add(GameObject player, Terrain ground)
    {
        var volume = Object.FindAnyObjectByType<Wind>().GetComponent<Volume>();
        var profile = volume.sharedProfile;
        profile.TryGet(out PhysicallyBasedSky sky);
        sky.spaceEmissionTexture.Override(Stars());
        sky.spaceEmissionMultiplier.Override(3);
        sky.spaceRotation.Override(Vector3.zero);
        sky.updateMode.Override(EnvironmentUpdateMode.Realtime);
        sky.updatePeriod.Override(0.5f);
        profile.TryGet(out VolumetricClouds clouds);
        clouds.shapeFactor.overrideState = true;
        // Rising air keeps reshaping the clouds while the wind carries them.
        clouds.verticalShapeWindSpeed.Override(4);
        clouds.verticalErosionWindSpeed.Override(8);
        T More<T>() where T : VolumeComponent
        {
            if (profile.TryGet(out T part)) return part;
            AssetDatabase.AddObjectToAsset(part = profile.Add<T>(), profile);
            return part;
        }
        More<ColorAdjustments>().saturation.overrideState = true;
        More<IndirectLightingController>().indirectDiffuseLightingMultiplier.overrideState = true;

        // The lake gets rougher with distance (down to 0.85). It must keep mirroring the dark shore there, or it shows the bright sky at dusk.
        profile.TryGet(out ScreenSpaceReflection mirror);
        mirror.screenFadeDistance.Override(0.02f);
        var hidden = new SerializedObject(mirror);
        foreach (var name in new[] { "m_MinSmoothness", "m_SmoothnessFadeStart" })
        {
            hidden.FindProperty(name + ".m_OverrideState").boolValue = true;
            hidden.FindProperty(name + ".m_Value").floatValue = 0.8f;
        }
        hidden.ApplyModifiedPropertiesWithoutUndo();
        profile.TryGet(out Fog fog);
        fog.tint.overrideState = fog.albedo.overrideState = true;
        foreach (var part in profile.components) EditorUtility.SetDirty(part);

        var day = volume.gameObject.AddComponent<Day>();
        day.sun = GameObject.Find("Sun").GetComponent<Light>();
        day.sun.gameObject.AddComponent<FarShadows>();
        day.moon = Moon();
        day.wisps = Wisps();
    }

    /// The disc lit from the side by a sun of its own (HDRP's manual shading), so that Day can set its phase (moonPhase); as bright as the emitted disc was.
    public static void Phases(Light moon)
    {
        var more = moon.GetComponent<HDAdditionalLightData>();
        more.celestialBodyShadingSource = HDAdditionalLightData.CelestialBodyShadingSource.Manual;
        var so = new SerializedObject(more);
        so.FindProperty("sunIntensity").floatValue = MoonSun;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    public const float MoonSun = 18000; // the full disc about as bright as the emitted one was

    static Light Moon()
    {
        var go = new GameObject("Moon");
        var moon = go.AddHDLight(LightType.Directional);
        var light = go.GetComponent<Light>();
        light.lightUnit = LightUnit.Lux;
        light.useColorTemperature = true;
        light.colorTemperature = 6500;
        light.color = new Color(0.6f, 0.76f, 1); // moonlight looks blue to eyes used to the dark
        moon.angularDiameter = 1.3f;
        moon.surfaceTint = Color.white * 0.013f; // a disc as bright as its light burns out to a second sun
        moon.surfaceTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/Texture/MoonAlbedo.png");
        moon.flareMultiplier = 0;
        Phases(go.GetComponent<Light>());
        moon.SetShadowResolutionOverride(true);
        moon.SetShadowResolution(2048);
        go.AddComponent<FarShadows>();
        go.SetActive(false);
        return light;
    }

    static LocalVolumetricFog Wisps()
    {
        var go = new GameObject("Mist wisps");
        go.transform.position = new Vector3(0, 11, 0);
        var fog = go.AddComponent<LocalVolumetricFog>();
        var size = new Vector3(2800, 26, 2000);
        const float tile = 160;
        float a = Wind.Heading * Mathf.Deg2Rad;
        fog.parameters.size = size;
        fog.parameters.volumeMask = MistShape();
        fog.parameters.textureTiling = new Vector3(size.x / tile, 1, size.z / tile);
        fog.parameters.textureScrollingSpeed = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f / tile;
        fog.parameters.positiveFade = new Vector3(0.1f, 0.6f, 0.1f);
        fog.parameters.negativeFade = new Vector3(0.1f, 0.01f, 0.1f);
        go.SetActive(false);
        return fog;
    }

    static float Hash(int x, int y, int z)
    {
        uint h = (uint)(x * 374761393 + y * 668265263) ^ (uint)(z * 1274126177);
        h = (h ^ (h >> 13)) * 1274126177;
        h = (h ^ (h >> 16)) * 2246822519;
        return (h ^ (h >> 15)) / (float)uint.MaxValue;
    }

    /// 0..1 noise that repeats every `wrap` units.
    static float Noise(Vector3 p, int wrap, int octaves)
    {
        float sum = 0, amp = 0.5f, total = 0;
        for (int o = 0; o < octaves; o++, p *= 2, wrap *= 2, amp *= 0.5f)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float u = Mathf.SmoothStep(0, 1, p.x - x), v = Mathf.SmoothStep(0, 1, p.y - y), w = Mathf.SmoothStep(0, 1, p.z - z);
            float At(int i, int j, int k) => Hash((x + i + wrap * 64) % wrap, (y + j + wrap * 64) % wrap, (z + k + wrap * 64) % wrap + o * 4096);
            float near = Mathf.Lerp(Mathf.Lerp(At(0, 0, 0), At(1, 0, 0), u), Mathf.Lerp(At(0, 1, 0), At(1, 1, 0), u), v);
            float far = Mathf.Lerp(Mathf.Lerp(At(0, 0, 1), At(1, 0, 1), u), Mathf.Lerp(At(0, 1, 1), At(1, 1, 1), u), v);
            sum += amp * Mathf.Lerp(near, far, w);
            total += amp;
        }
        return sum / total;
    }

    static Texture3D MistShape()
    {
        var made = AssetDatabase.LoadAssetAtPath<Texture3D>(MistPath);
        if (made) return made;
        const int n = 64, tall = 16;
        var pixels = new Color32[n * n * tall];
        for (int z = 0; z < n; z++)
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < n; x++)
                {
                    float thick = Mathf.InverseLerp(0.42f, 0.72f, Noise(new Vector3(x * 5f / n, y * 2f / tall, z * 5f / n), 5, 4));
                    pixels[x + n * (y + tall * z)] = new Color32(255, 255, 255, (byte)(255 * thick));
                }
        made = new Texture3D(n, tall, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
        made.SetPixels32(pixels);
        made.Apply();
        AssetDatabase.CreateAsset(made, MistPath);
        return made;
    }

    /// An invented night sky, brighter than the real one so that it reads on a screen.
    static Cubemap Stars()
    {
        var made = AssetDatabase.LoadAssetAtPath<Cubemap>(StarsPath);
        if (made) return made;
        const int n = 1024;

        // The band stands up out of the lake as seen from the camp, an hour after midnight.
        var back = Quaternion.Inverse(Day.Turn(1));
        var core = back * new Vector3(-0.9f, 0.3f, -0.45f).normalized;
        var across = Vector3.Cross(core, back * new Vector3(0.2f, 1, 0.35f)).normalized;

        var faces = new Color[6][];
        Vector3 Towards(int face, float u, float v) => face switch
        {
            0 => new(1, -v, -u), 1 => new(-1, -v, u), 2 => new(u, 1, v), 3 => new(u, -1, -v), 4 => new(u, -v, 1), _ => new(-u, -v, -1),
        };
        for (int f = 0; f < 6; f++)
        {
            var face = faces[f] = new Color[n * n];
            int side = f;
            Parallel.For(0, n, j =>
            {
                for (int i = 0; i < n; i++)
                    face[j * n + i] = MilkyWay(Towards(side, (i + 0.5f) * 2 / n - 1, (j + 0.5f) * 2 / n - 1).normalized, core, across);
            });
        }

        var rng = new System.Random(5);
        float R() => (float)rng.NextDouble();
        for (int s = 0; s < 30000; s++)
        {
            Vector3 d;
            do d = new Vector3(R() * 2 - 1, R() * 2 - 1, R() * 2 - 1); while (d.sqrMagnitude > 1 || d.sqrMagnitude < 0.01f);
            d.Normalize();
            // Faint stars crowd towards the band.
            float magnitude = Mathf.Max(-1.2f, 6.9f + Mathf.Log10(R() + 1e-6f) / 0.51f);
            if (magnitude > 4 && R() > 0.35f + Mathf.Exp(-Mathf.Pow(Vector3.Dot(d, across) / 0.25f, 2))) continue;
            float power = 0.6f * Mathf.Pow(10, -0.28f * magnitude), warm = R();
            var colour = Color.Lerp(new Color(0.7f, 0.82f, 1.1f), new Color(1.1f, 0.92f, 0.75f), warm * warm) * power;
            float spread = magnitude < 1.5f ? 0.7f : 0.55f;
            for (int f = 0; f < 6; f++)
            {
                Vector3 middle = Towards(f, 0, 0), right = Towards(f, 1, 0) - middle, down = Towards(f, 0, 1) - middle;
                float ahead = Vector3.Dot(d, middle);
                if (ahead < 0.5f) continue;
                float x = (Vector3.Dot(d, right) / ahead + 1) * n / 2 - 0.5f, y = (Vector3.Dot(d, down) / ahead + 1) * n / 2 - 0.5f;
                for (int b = Mathf.Max(0, (int)y - 2); b <= Mathf.Min(n - 1, (int)y + 3); b++)
                    for (int a = Mathf.Max(0, (int)x - 2); a <= Mathf.Min(n - 1, (int)x + 3); a++)
                        faces[f][b * n + a] += colour * Mathf.Exp(-((a - x) * (a - x) + (b - y) * (b - y)) / (2 * spread * spread));
            }
        }

        made = new Cubemap(n, TextureFormat.RGBAHalf, true);
        for (int f = 0; f < 6; f++) made.SetPixels(faces[f], (CubemapFace)f);
        made.Apply();
        EditorUtility.CompressCubemapTexture(made, TextureFormat.BC6H, TextureCompressionQuality.Normal);
        AssetDatabase.CreateAsset(made, StarsPath);
        return made;
    }

    static Color MilkyWay(Vector3 d, Vector3 core, Vector3 across)
    {
        float off = Vector3.Dot(d, across) + (Noise(d * 3 + Vector3.one * 9, 64, 3) - 0.5f) * 0.12f;
        float centre = Mathf.Exp(-Mathf.Pow(Vector3.Angle(d, core) / 45, 2));
        float wide = 0.11f + 0.09f * centre;
        float glow = Mathf.Exp(-Mathf.Pow(off / wide, 2)) * (0.3f + 0.7f * centre) + 0.12f * Mathf.Exp(-Mathf.Pow(off / 0.4f, 2));
        glow *= 0.35f + 1.3f * Noise(d * 9 + Vector3.one * 20, 64, 5);
        // Dark dust runs along the middle and breaks up towards the edges.
        float dust = Mathf.InverseLerp(0.42f, 0.66f, Noise(d * 7 + Vector3.one * 40, 64, 6) + 0.16f * Mathf.Exp(-Mathf.Pow(off / 0.05f, 2)) - 0.04f);
        dust *= Mathf.Exp(-Mathf.Pow(off / (wide * 1.1f), 2));
        glow *= 1 - 0.85f * dust;
        glow *= 0.75f + 0.5f * Noise(d * 160 + Vector3.one * 300, 1024, 2); // unresolved stars
        var tint = Color.Lerp(new Color(0.72f, 0.84f, 1.1f), new Color(1.02f, 0.94f, 0.86f), centre * 0.8f + dust * 0.3f);
        return (tint * glow + new Color(0.125f, 0.16f, 0.215f)) * 0.012f; // after moonset this alone lights the land: with the blue it had, pebbles and foam were deep blue and the rest black
    }

    /// A player with the day in it, for Tools/check_day.sh. Mist wisps and changes over time only show in a running game.
    public static void BuildCheck()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        if (!Object.FindAnyObjectByType<Day>()) Add(GameObject.Find("Player"), GameObject.Find("Ground").GetComponent<Terrain>());
        const string scene = "Assets/Scenes/DayCheck.unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scene, true);
        AssetDatabase.SaveAssets();
        PlayerSettings.runInBackground = true;
        PlayerSettings.enableFrameTimingStats = true;
        var result = BuildPipeline.BuildPlayer(new[] { scene }, "Builds/DayCheck.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        AssetDatabase.DeleteAsset(scene);
        Debug.Log(result.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? "DAY PLAYER BUILT" : "PLAYER FAILED");
    }

    // Two runs, because pictures rendered in one editor call pile up in memory.
    public static void ShootLight() => Shoot(("dusk", 19.1, false), ("dawn", 5.4, false), ("sunlit-mist", 6.2, false), ("sunlit-mist", 6.2, true), ("noon", 12, false));
    public static void ShootNight() => Shoot(("midnight", 0, false), ("midnight", 0, true), ("starlight", 3, false), ("evening", Day.Start, false));

    /// Renders moments of the day from the shore or the overlook to Logs/day, without saving the scene.
    static void Shoot(params (string name, double hour, bool high)[] pictures)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var cam = Camera.main;
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        var sun = GameObject.Find("Sun").transform.forward;
        Add(cam.transform.root.gameObject, ground);
        Debug.Assert(Vector3.Angle(-Day.ToSun(Day.Start), sun) < 0.2f, "The day does not start at the evening look");
        var trees = Object.FindAnyObjectByType<Trees>();
        var day = Object.FindAnyObjectByType<Day>();
        day.GetComponent<Volume>().profile.TryGet(out Exposure exposure);
        exposure.adaptationMode.Override(AdaptationMode.Fixed);
        ShaderUtil.allowAsyncCompilation = false; // or the first pictures lack whatever is still compiling
        float before = Wind.Gust(Vector3.zero);
        day.GetComponent<Wind>().Blow(1);
        Debug.Assert(Mathf.Abs(Wind.Gust(Vector3.zero) - before) < 0.02f, "Gusts jump when the wind changes");
        Directory.CreateDirectory("Logs/day");
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var shore = cam.transform.position;
        var hill = new Vector3(1290, 0, 500);
        hill.y = ground.SampleHeight(hill) + Landscape.Bottom + 40;
        foreach (var (name, hour, high) in pictures)
        {
            day.Show(hour);
            Debug.Log($"DAY {name} night {Day.IsNight} wind {Wind.Force:0.00} sun {day.sun.isActiveAndEnabled} {day.sun.shadows} moon {day.moon.isActiveAndEnabled} {day.moon.shadows}");
            if (high) cam.transform.SetPositionAndRotation(hill, Quaternion.LookRotation(new Vector3(Land.Lake.x, -60, Land.Lake.y) - hill));
            else cam.transform.SetPositionAndRotation(shore, Quaternion.Euler(-12, -105, 0));
            trees.Spawn();
            for (int i = 0; i < 30; i++)
            {
                // Little time passes between these renders, so the sky light would stay that of the last picture.
                if (i % 10 == 0) ((HDRenderPipeline)RenderPipelineManager.currentPipeline)?.RequestSkyEnvironmentUpdate();
                cam.Render();
            }
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"Logs/day/{name}-{(high ? "overlook" : "shore")}.png", image.EncodeToPNG());
        }
        Debug.Log("DAY SHOTS DONE");
    }
}
