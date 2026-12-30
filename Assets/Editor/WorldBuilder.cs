using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Rebuilds the whole scene from code: Unity -executeMethod WorldBuilder.Build
public static class WorldBuilder
{
    const string World = "Assets/World/", ScenePath = "Assets/Scenes/Lake.unity";

    [MenuItem("WildCamping/Rebuild World")]
    public static void Build()
    {
        SetUpProject();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var layers = GroundLayers();

        var heights = Worn(2049, Landscape.Size, 900_000, 7);
        Sites.Shape(heights);
        var ground = MakeTerrain("Ground", heights, Landscape.Size, 2048, layers);
        ground.heightmapPixelError = 3;

        // Mountains beyond the playable map, lowered where the real ground covers them.
        const float far = 16384;
        var distant = Worn(1025, far, 250_000, 11, 400);
        for (int j = 0; j < 1025; j++)
            for (int i = 0; i < 1025; i++)
                if (Mathf.Max(Mathf.Abs(i - 512), Mathf.Abs(j - 512)) * 16 < Landscape.Size / 2 - 16)
                    distant[j, i] = Mathf.Max(0, distant[j, i] - 150 / Landscape.Height);
        var backdrop = MakeTerrain("Distant mountains", distant, far, 1024, layers);
        Object.DestroyImmediate(backdrop.GetComponent<TerrainCollider>());

        Lake();
        Sun();
        Sky();
        var camp = Viewer(ground);
        Forest.Plant(ground, camp);
        var player = GameObject.Find("Player");
        GroundBuilder.Add(player, ground);
        PlacesBuilder.Add(player, ground);
        CampBuilder.Add(player, ground);
        ClimbBuilder.Add(player, ground);
        BodyBuilder.Add(player, ground);
        WildlifeBuilder.Add(player, ground);
        SoundBuilder.Add(player, ground);
        CampLifeBuilder.Add(player, ground);
        DayBuilder.Add(player, ground);
        MirrorBuilder.Add(player, ground);
        RainBuilder.Add(player, ground);
        FrameBuilder.Add(player, ground);

        GroundBuilder.Refine(ground);
        StreamBuilder.Add(player, ground);
        SpringBuilder.Add(player, ground);
        WallBuilder.Add(player, ground);
        BoatBuilder.Add(player, ground);
        ShallowsBuilder.Add(player, ground);
        MapBuilder.Add(player, ground);
        TarnBuilder.Add(player, ground);
        StoneBuilder.Add(player, ground);
        BoulderBuilder.Add(player, ground);
        TraderBuilder.Add(player, ground);
        TackleBuilder.Add(player, ground);
        ShoreBuilder.Add(player, ground);
        RainBuilder.Settle(ground);
        GuideBuilder.Add(player, ground); // last: it looks for the things the others put there
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("WORLD BUILT");
    }

    /// Landscape.Build and Erode, which took 95 s of every world, made once and kept for all checkouts under the text of the code they come from.
    internal static float[,] Worn(int n, float size, int drops, int seed, float hold = 120)
    {
        string code = System.IO.File.ReadAllText("Assets/Scripts/Landscape.cs") + System.IO.File.ReadAllText("Assets/Scripts/Places/Land.cs") + $"{n} {size} {drops} {seed} {hold} {Application.unityVersion}";
        string folder = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile) + "/Library/Caches/WildCampingLand/", path = folder + Hash128.Compute(code) + ".bytes";
        int one = n * n * sizeof(float);
        bool walked = size == Landscape.Size; // then Erode makes the first land too
        var h = new float[n, n];
        if (System.IO.File.Exists(path) && System.IO.File.ReadAllBytes(path) is var kept && kept.Length == (walked ? 2 : 1) * one)
        {
            System.Buffer.BlockCopy(kept, 0, h, 0, one);
            if (walked) System.Buffer.BlockCopy(kept, one, Land.First = new float[n, n], 0, one);
            Debug.Log($"LAND kept {path}");
            return h;
        }
        h = Landscape.Build(n, size);
        Landscape.Erode(h, size, drops, seed, hold);
        var bytes = new byte[(walked ? 2 : 1) * one];
        System.Buffer.BlockCopy(h, 0, bytes, 0, one);
        if (walked) System.Buffer.BlockCopy(Land.First, 0, bytes, one, one);
        System.IO.Directory.CreateDirectory(folder);
        string half = path + System.Diagnostics.Process.GetCurrentProcess().Id;
        System.IO.File.WriteAllBytes(half, bytes);
        System.IO.File.Copy(half, path, true); System.IO.File.Delete(half);
        Debug.Log($"LAND made {path}");
        return h;
    }

    static void SetUpProject()
    {
        PlayerSettings.companyName = "EpsteinKim";
        PlayerSettings.productName = "WildCamping";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        settings.FindProperty("activeInputHandler").intValue = 1; // Input System only
        settings.ApplyModifiedPropertiesWithoutUndo();

        const string path = "Assets/HDRPDefaultResources/HDRP.asset";
        var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(path);
        if (!asset)
        {
            asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(asset, path);
        }
        var s = asset.currentPlatformRenderPipelineSettings;
        s.supportWater = true;
        s.waterScriptInteractionsMode = WaterScriptInteractionsMode.GPUReadback;
        s.supportVolumetricClouds = true;
        s.supportVolumetrics = true;
        s.supportSSR = true;
        s.supportSSRTransparent = true;
        s.supportSSAO = true;
        s.supportDistortion = true; // the hot air over the campfire (the second pass of Flame.shader)
        s.supportDecals = false; // none are placed, and only being ready for them costs up to 0.9 ms; rings and wakes on the water are another feature
        s.gpuResidentDrawerSettings.mode = GPUResidentDrawerMode.InstancedDrawing;
        s.gpuResidentDrawerSettings.enableOcclusionCullingInCameras = true;
        // Draw at two thirds of the resolution and rebuild the rest from previous frames.
        s.dynamicResolutionSettings.enabled = true;
        s.dynamicResolutionSettings.dynResType = DynamicResolutionType.Software;
        s.dynamicResolutionSettings.useMipBias = true;
        s.dynamicResolutionSettings.upsampleFilter = DynamicResUpscaleFilter.TAAU;
        s.dynamicResolutionSettings.advancedUpscalersByPriority = new System.Collections.Generic.List<AdvancedUpscalers> { AdvancedUpscalers.STP };
        s.dynamicResolutionSettings.forceResolution = true;
        s.dynamicResolutionSettings.forcedPercentage = 67;
        asset.currentPlatformRenderPipelineSettings = s;
        EditorUtility.SetDirty(asset);
        var graphics = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
        graphics.FindProperty("m_BrgStripping").intValue = (int)BatchRendererGroupStrippingMode.KeepAll;
        graphics.ApplyModifiedPropertiesWithoutUndo();
        GraphicsSettings.defaultRenderPipeline = asset;
    }

    static TerrainLayer[] GroundLayers() => new[]
    {
        Layer("grass", 9, 0.12f), Layer("forest", 4, 0.15f), Layer("rock", 26, 0.2f, 0.5f), Layer("pebble", 3, 0.35f), Layer("snow", 8, 0.4f),
        Layer("cliff", 67, 0.2f, 1.6f),
    };

    static TerrainLayer Layer(string name, float tile, float smoothness, float brightness = 1)
    {
        string art = "Assets/Art/Ground/" + name, path = World + name + ".terrainlayer";
        var importer = (TextureImporter)AssetImporter.GetAtPath(art + "_n.jpg");
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (!layer) AssetDatabase.CreateAsset(layer = new TerrainLayer(), path);
        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "_d.jpg");
        layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "_n.jpg");
        layer.tileSize = Vector2.one * tile;
        layer.smoothness = smoothness;
        layer.diffuseRemapMax = new Vector4(brightness, brightness, brightness, 1);
        EditorUtility.SetDirty(layer);
        return layer;
    }

    static Terrain MakeTerrain(string name, float[,] heights, float size, int splat, TerrainLayer[] layers)
    {
        var data = new TerrainData { heightmapResolution = heights.GetLength(0), alphamapResolution = splat, baseMapResolution = 1024 };
        data.size = new Vector3(size, Landscape.Height, size);
        data.SetHeights(0, 0, heights);
        AssetDatabase.CreateAsset(data, World + name + ".asset");
        data.terrainLayers = layers;
        data.SetAlphamaps(0, 0, Paint(heights, size, splat, layers.Length));

        var go = Terrain.CreateTerrainGameObject(data);
        go.name = name;
        go.transform.position = new Vector3(-size / 2, Landscape.Bottom, -size / 2);
        var terrain = go.GetComponent<Terrain>();
        var material = new Material(GraphicsSettings.currentRenderPipeline.defaultTerrainMaterial);
        material.EnableKeyword("_TERRAIN_8_LAYERS");
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_TERRAIN_INSTANCED_PERPIXEL_NORMAL");
        material.SetFloat("_EnableInstancedPerPixelNormal", 1);
        AssetDatabase.CreateAsset(material, World + name + ".mat");
        terrain.materialTemplate = material;
        terrain.drawInstanced = true;
        terrain.basemapDistance = 1500;
        return terrain;
    }

    static float[,,] Paint(float[,] h, float size, int splat, int layers)
    {
        var map = new float[splat, splat, layers];
        int n = h.GetLength(0);
        float cell = size / (n - 1);
        Parallel.For(0, splat, j =>
        {
            for (int i = 0; i < splat; i++)
            {
                int x = Mathf.Clamp(i * (n - 1) / (splat - 1), 1, n - 2), z = Mathf.Clamp(j * (n - 1) / (splat - 1), 1, n - 2);
                float y = h[z, x] * Landscape.Height + Landscape.Bottom;
                float gx = (h[z, x + 1] - h[z, x - 1]) * Landscape.Height / (2 * cell), gz = (h[z + 1, x] - h[z - 1, x]) * Landscape.Height / (2 * cell);
                float slope = Mathf.Sqrt(gx * gx + gz * gz);
                float wx = i * size / splat, wz = j * size / splat;
                float patch = Mathf.PerlinNoise(wx / 60 + 900, wz / 60 + 900) * 0.6f + Mathf.PerlinNoise(wx / 13 + 300, wz / 13 + 300) * 0.4f;

                float left = 1;
                float Take(float amount) { float t = left * Mathf.Clamp01(amount); left -= t; return t; }
                map[j, i, 3] = Take((0.9f + patch * 1.3f - y) / 0.6f);
                float rock = Take((slope - 0.62f - patch * 0.25f) / 0.2f);
                // Two rock types at different scales hide the tiling on far walls.
                float strata = Mathf.SmoothStep(0.15f, 0.85f, (Mathf.PerlinNoise(wx / 210 + 70, wz / 210 + 70) * 0.6f + Mathf.PerlinNoise(wx / 37, y / 23 + wz / 90) * 0.4f - 0.3f) / 0.4f);
                map[j, i, 2] = rock * (1 - strata);
                map[j, i, 5] = rock * strata;
                map[j, i, 4] = Take((y - 430 - patch * 160) / 90 * Mathf.Clamp01((1.1f - slope) / 0.3f));
                map[j, i, 1] = Take((patch - 0.5f) / 0.15f);
                map[j, i, 0] = left;
            }
        });
        return map;
    }

    static void Lake()
    {
        var water = new GameObject("Lake").AddComponent<WaterSurface>();
        water.surfaceType = WaterSurfaceType.OceanSeaLake;
        water.geometryType = WaterGeometryType.Infinite;
        water.scriptInteractions = true;
        water.largeWindSpeed = Wind.Speed * 1.4f;
        water.largeOrientationValue = Wind.Heading;
        water.ripplesMotionMode = WaterPropertyOverrideMode.Inherit;
        water.largeChaos = 0.9f;
        water.ripplesWindSpeed = 4;
        water.refractionColor = new Color(0.12f, 0.42f, 0.4f).linear;
        water.scatteringColor = new Color(0.02f, 0.16f, 0.17f).linear;
        water.maxRefractionDistance = 0.6f;
        water.absorptionDistance = 12; // at 4 a fish 15 cm down and 4 m off was not to be seen: HDRP measures along the unbent line of sight and applies it twice
        water.caustics = false; // LightNet.hlsl draws them, the water asks for them itself (WaterLighting.compute)
    }

    static void Sun()
    {
        var go = new GameObject("Sun");
        // Low in the west (-x), shining east across the lake.
        go.transform.rotation = Quaternion.Euler(13, 98, 0);
        var sun = go.AddHDLight(LightType.Directional);
        var light = go.GetComponent<Light>();
        light.lightUnit = LightUnit.Lux;
        light.intensity = 100000;
        light.useColorTemperature = true;
        light.colorTemperature = 5900;
        light.shadows = LightShadows.Soft;
        sun.angularDiameter = 0.6f;
        sun.SetShadowResolutionOverride(true);
        sun.SetShadowResolution(2048);
    }

    static void Sky()
    {
        string path = World + "Evening.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        T Add<T>() where T : VolumeComponent
        {
            var c = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        var env = Add<VisualEnvironment>();
        env.skyType.Override(SkySettings.GetUniqueID<PhysicallyBasedSky>());
        env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        env.windOrientation.Override(Wind.Heading);
        env.windSpeed.Override(Wind.Speed * 3.6f * 3); // km/h, faster aloft
        Add<PhysicallyBasedSky>();

        var fog = Add<Fog>();
        fog.enabled.Override(true);
        fog.enableVolumetricFog.Override(true);
        fog.meanFreePath.Override(3500);
        fog.baseHeight.Override(0);
        fog.maximumHeight.Override(260);
        fog.maxFogDistance.Override(20000);
        fog.anisotropy.Override(0.6f);
        fog.depthExtent.Override(300);

        var clouds = Add<VolumetricClouds>();
        clouds.enable.Override(true);
        clouds.cloudPreset = VolumetricClouds.CloudPresets.Sparse;
        clouds.bottomAltitude.Override(2200);

        Add<DiffusionProfileList>().diffusionProfiles.Override(new[] { Forest.Leaves });
        Add<WaterRendering>().enable.Override(true);
        Add<ScreenSpaceReflection>().enabled.Override(true);
        Add<ScreenSpaceAmbientOcclusion>().intensity.Override(1);

        var shadows = Add<HDShadowSettings>();
        shadows.maxShadowDistance.Override(900);

        var exposure = Add<Exposure>();
        exposure.mode.Override(ExposureMode.AutomaticHistogram);
        exposure.limitMin.Override(4);
        exposure.limitMax.Override(15);
        exposure.compensation.Override(0.3f);

        Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        Add<Bloom>().intensity.Override(0.15f);

        var volume = new GameObject("Sky and weather").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
        volume.gameObject.AddComponent<Wind>();
    }

    static Vector3 Viewer(Terrain ground)
    {
        // Walk west from the eastern hills until just above the waterline.
        var p = new Vector3(1500, 0, 60);
        while (ground.SampleHeight(p) + Landscape.Bottom > 1.6f) p.x -= 1;
        p.y = ground.SampleHeight(p) + Landscape.Bottom;

        var player = new GameObject("Player");
        player.transform.SetPositionAndRotation(p + Vector3.up * 0.1f, Quaternion.Euler(0, -105, 0)); // a little south of west: straight west the first evening's sun stood in the middle of the first look
        var body = player.AddComponent<CharacterController>();
        body.height = 1.8f;
        body.center = Vector3.up * 0.9f;
        body.slopeLimit = 50;
        var eye = new GameObject("Eye") { tag = "MainCamera" };
        eye.transform.SetParent(player.transform, false);
        eye.transform.localPosition = Vector3.up * 1.65f;
        var cam = eye.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 20000;
        cam.fieldOfView = 65;
        var view = eye.AddComponent<HDAdditionalCameraData>();
        view.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
        view.allowDynamicResolution = true;
        eye.AddComponent<AudioListener>();
        player.AddComponent<Walker>();
        Tackle(player, ground);
        return p;
    }

    static void Tackle(GameObject player, Terrain ground)
    {
        Material Skin(string name, Color colour, float smoothness, float metal = 0)
        {
            string path = World + "tackle_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metal);
            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }
        var angler = player.AddComponent<Angler>();
        angler.ground = ground;
        angler.water = GameObject.Find("Lake").GetComponent<WaterSurface>();
        angler.rodSkin = Skin("rod", new Color(0.035f, 0.045f, 0.04f), 0.75f);
        angler.corkSkin = Skin("cork", new Color(0.5f, 0.34f, 0.2f), 0.15f);
        angler.lineSkin = Skin("line", new Color(0.75f, 0.78f, 0.75f), 0.6f);
        // Drawn as a transparent, which writes no depth: the water's screen reflections then cannot find it. They did, and a thread thinner than a
        // pixel mirrored without the smoothing it gets above the water fell into a dark dash under the float that jumped from frame to frame.
        // Set here and not in the running game, or the build would leave this variant of the shader out.
        HDMaterial.SetSurfaceType(angler.lineSkin, true);
        HDMaterial.ValidateMaterial(angler.lineSkin);
        EditorUtility.SetDirty(angler.lineSkin);
        angler.redSkin = Skin("red", new Color(0.7f, 0.05f, 0.02f), 0.8f);
        angler.whiteSkin = Skin("white", new Color(0.85f, 0.84f, 0.8f), 0.8f);
    }

    /// Renders fixed viewpoints to Logs/shots so the look can be checked without opening the editor.
    public static void Shoot()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var cam = Camera.main;
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        Object.FindAnyObjectByType<Trees>().Spawn();
        Directory.CreateDirectory("Logs/shots");
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        void Shot(string name)
        {
            for (int i = 0; i < 60; i++) cam.Render();
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes("Logs/shots/" + name + ".png", image.EncodeToPNG());
        }
        Shot("1-shore-west");
        cam.transform.rotation = Quaternion.Euler(-4, 60, 0);
        Shot("2-shore-mountains");
        var hill = new Vector3(1300, 0, 900);
        cam.transform.position = new Vector3(hill.x, ground.SampleHeight(hill) + Landscape.Bottom + 40, hill.z);
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(-100, -60, -50) - cam.transform.position);
        Shot("3-overlook");
        cam.transform.SetPositionAndRotation(new Vector3(0, 3200, -3000), Quaternion.Euler(48, 0, 0));
        Shot("4-aerial");
        // Inside the densest wood within reach of the shore.
        var trees = ground.terrainData.treeInstances;
        var best = Vector3.zero;
        int most = 0;
        for (int i = 0; i < trees.Length; i += 97)
        {
            var at = Vector3.Scale(trees[i].position, ground.terrainData.size) + ground.transform.position;
            if (at.y > 60 || new Vector2(at.x, at.z).magnitude > 1500) continue;
            int near = trees.Count(t => (t.position - trees[i].position).sqrMagnitude < 1e-4f);
            if (near > most) { most = near; best = at; }
        }
        var floor = best + new Vector3(2.5f, 0, 2.5f);
        floor.y = ground.SampleHeight(floor) + Landscape.Bottom + 1.65f;
        cam.transform.SetPositionAndRotation(floor, Quaternion.Euler(-6, -80, 0));
        Shot("5-wood");
        System.Threading.Thread.Sleep(1500);
        Shot("6-wood-later");
        Debug.Log("SHOTS DONE");
    }
}
