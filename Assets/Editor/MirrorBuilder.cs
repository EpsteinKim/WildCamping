using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Gives the lake and the pond a picture of what stands around them, for where the screen does not show it.
public static class MirrorBuilder
{
    /// After DayBuilder.Add, whose settings for screen-space reflection this builds on.
    public static void Add(GameObject player, Terrain ground)
    {
        // HDRP's water lifts the direction in which it looks up the sky by 11 degrees; ours does not, or no picture could line up.
        var global = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/HDRPDefaultResources/HDRenderPipelineGlobalSettings.asset"));
        // And its screen-space reflection leaves black scraps of the hands on water one looks steeply down on; ours does not trace those rays.
        // And its closed cloud is lit from below by ground in full sun; ours from above.
        foreach (var (field, ours) in new[] { ("m_WaterLightingCS", "WaterLighting"), ("m_ScreenSpaceReflectionsCS", "ScreenSpaceReflections"), ("m_VolumetricCloudsTraceCS", "VolumetricCloudsTrace") })
        {
            var part = global.GetIterator();
            while (part.Next(true) && part.name != field) { }
            part.objectReferenceValue = AssetDatabase.LoadAssetAtPath<ComputeShader>($"Assets/Shaders/{ours}.compute");
        }
        global.ApplyModifiedPropertiesWithoutUndo();

        Object.FindAnyObjectByType<Wind>().GetComponent<Volume>().sharedProfile.TryGet(out ScreenSpaceReflection screen);
        // Every midge and the rod cost a ray some steps on its way; 32 were not enough to get past them.
        screen.quality.Override(3);
        var hidden = new SerializedObject(screen);
        hidden.FindProperty("m_RayMaxIterations.m_OverrideState").boolValue = true;
        hidden.FindProperty("m_RayMaxIterations.m_Value").intValue = 128;
        hidden.ApplyModifiedPropertiesWithoutUndo();
        screen.screenFadeDistance.Override(0.25f); // an eighth of the width at each edge: in 4 % the change to the picture below was an upright line that went with the head
        EditorUtility.SetDirty(screen);

        var angler = player.GetComponent<Angler>();
        AfterWater(angler.rodSkin);
        foreach (var r in angler.handle.GetComponentsInChildren<Renderer>()) foreach (var m in r.sharedMaterials) AfterWater(m);
        foreach (var old in Object.FindObjectsByType<Mirror>(FindObjectsInactive.Include)) Object.DestroyImmediate(old.gameObject); // BuildCheck opens a scene that has them
        foreach (var (water, reach) in new[] { (angler.water, 12000f), (angler.pond, 80f) }) if (water) Reflect(water, reach, ground);
    }

    static ComputeShader Cleaner => AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/Shaders/MirrorClean.compute");

    internal static void Reflect(WaterSurface water, float reach, Terrain ground)
    {
        // At one's feet HDRP's 0.95 smeared the sun over 2.5 degrees, a white blotch; now it breaks into small sharp glints. From 100 m on it is as rough as before, for waves too small to be drawn there.
        (water.startSmoothness, water.smoothnessFadeStart, water.smoothnessFadeDistance) = (0.98f, 4, 596);
        var go = new GameObject(water.name + " mirror", typeof(ReflectionProbe), typeof(HDAdditionalReflectionData));
        var probe = go.GetComponent<HDAdditionalReflectionData>();
        probe.influenceVolume.shape = InfluenceShape.Box;
        probe.influenceVolume.boxSize = new Vector3(reach, 10, reach);
        probe.influenceVolume.boxBlendDistancePositive = Vector3.up * (Mirror.Above * 0.75f);
        ref var s = ref probe.settingsRaw;
        (s.mode, s.realtimeMode, s.timeSlicing) = (ProbeSettings.Mode.Realtime, ProbeSettings.RealtimeMode.OnDemand, true);
        s.proxySettings.useInfluenceVolumeAsProxyVolume = false; // as if all stood infinitely far
        s.cubeResolution.useOverride = true;
        s.cubeResolution.@override = CubeReflectionResolution.CubeReflectionResolution1024;
        s.lighting.fadeDistance = 100000;
        // The rod, the hands and the grass at the feet move; leave them to the screen. And from under the shore a boulder close by, cut at 8 m, hung as a dark sickle in the rainy lake.
        s.cameraSettings.frustum.nearClipPlaneRaw = 16;
        s.cameraSettings.frustum.farClipPlaneRaw = 20000;
        s.cameraSettings.customRenderingSettings = true;
        void Set(FrameSettingsField field, bool on)
        {
            probe.frameSettingsOverrideMask.mask[(uint)field] = true;
            probe.frameSettings.SetEnabled(field, on);
        }
        foreach (var off in new[] { FrameSettingsField.Water, FrameSettingsField.TransparentObjects, FrameSettingsField.Decals, FrameSettingsField.SubsurfaceScattering, FrameSettingsField.MotionVectors, FrameSettingsField.CustomPass, FrameSettingsField.ContactShadows, FrameSettingsField.Refraction, FrameSettingsField.Distortion }) Set(off, false);
        foreach (var on in new[] { FrameSettingsField.AtmosphericScattering, FrameSettingsField.Volumetrics, FrameSettingsField.VolumetricClouds, FrameSettingsField.ShadowMaps }) Set(on, true);
        // Half as many pixels to a degree as the screen, so trees may switch to lighter models twice as near.
        Set(FrameSettingsField.LODBias, true);
        Set(FrameSettingsField.LODBiasMode, true);
        (probe.frameSettings.lodBiasMode, probe.frameSettings.lodBias) = (LODBiasMode.ScaleQualitySettings, 0.5f);
        var mirror = go.AddComponent<Mirror>();
        (mirror.water, mirror.ground, mirror.clean) = (water, ground, Cleaner);
        probe.enabled = false; // Mirror switches it on, or the first frames would draw it unasked
    }

    /// The sky that lights and is mirrored is drawn anew every half second of play, and in a picture without playing no time passes: after Day.Show the water went on
    /// mirroring the sky of the first hour, noon's at dusk, and the eye closed against it until hands and sleeves were black. Asked for before every cam.Render() it follows the hour, for the first camera of that picture only.
    internal static void Fresh() => (RenderPipelineManager.currentPipeline as HDRenderPipeline)?.RequestSkyEnvironmentUpdate();

    /// What Mirror does when the game runs, for a picture taken without playing. Without it water mirrors the bare sky wherever the screen does not help:
    /// under rain clouds brown, with a bright rim where the two meet.
    internal static void Take(Camera cam)
    {
        taken = Day.Clock;
        var eye = cam.transform.position;
        var own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        foreach (var mirror in Object.FindObjectsByType<Mirror>(FindObjectsSortMode.None))
        {
            if (!mirror.water) continue; // a check that took the lake away (GrillCheck)
            float high = eye.y - mirror.water.transform.position.y;
            if (!mirror.water.isActiveAndEnabled || high is < 0 or > 30) continue;
            var probe = mirror.GetComponent<HDAdditionalReflectionData>();
            mirror.transform.position = eye + Vector3.down * 2 * high;
            var box = probe.influenceVolume;
            box.boxSize = new Vector3(box.boxSize.x, 2 * (high + Mirror.Above), box.boxSize.z);
            probe.enabled = true;
            probe.PrepareCulling();
            ReflectionProbe.UpdateCachedState(); // or culling still knows the box as it was saved
            if (!mirror.clean) mirror.clean = Cleaner; // a world built before it
            mirror.Watch(true);
            var left = typeof(HDProbe).GetMethod("HasRemainingRenderSteps", own);
            for (int i = 0, rounds = 0; i < 20; i++)
            {
                if (i >= 1 && !(bool)left.Invoke(probe, null))
                {
                    if (++rounds > 2) break; // twice, as Mirror does after a leap: the first is lit by the sky of the hour before
                    probe.RequestRenderNextUpdate();
                }
                Fresh(); // a face a picture, as in the game: it comes before the eye's own camera and gets the new sky
                // All this is one frame to HDRP, and it draws a face only once in a frame.
                typeof(HDProbe).GetField("m_LastStepFrameCount", own).SetValue(probe, -1);
                cam.Render();
            }
            AsyncGPUReadback.WaitAllRequests(); // its warning of bad pixels
            mirror.Watch(false);
        }
    }

    static double taken;

    /// Takes it anew only where Mirror would: at another place or another hour. Every tool that draws through BodyCheck.Render has it without asking.
    internal static void Keep(Camera cam)
    {
        var eye = cam.transform.position;
        foreach (var mirror in Object.FindObjectsByType<Mirror>(FindObjectsSortMode.None))
        {
            if (!mirror.water) continue; // a check that took the lake away (GrillCheck)
            float high = eye.y - mirror.water.transform.position.y;
            if (!mirror.water.isActiveAndEnabled || high is < 0 or > 30) continue;
            if (mirror.GetComponent<HDAdditionalReflectionData>().enabled && System.Math.Abs(Day.Clock - taken) < 0.2 && (mirror.transform.position - eye - Vector3.down * 2 * high).sqrMagnitude < 25) continue;
            Take(cam);
            return;
        }
    }

    /// Draws a solid thing after the picture that the water mirrors is taken, or the turning view leaves copies of it in the reflection.
    internal static void AfterWater(Material m)
    {
        foreach (var (name, value) in new[] { ("_SurfaceType", 1), ("_TransparentZWrite", 1), ("_TransparentWritingMotionVec", 1), ("_ReceivesSSRTransparent", 0) }) m.SetFloat(name, value);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
    }

    /// A player for Tools/check_mirror.sh.
    public static void BuildCheck()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Add(GameObject.Find("Player"), GameObject.Find("Ground").GetComponent<Terrain>());
        const string scene = "Assets/Scenes/MirrorCheck.unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scene, true);
        AssetDatabase.SaveAssets();
        PlayerSettings.runInBackground = true;
        PlayerSettings.enableFrameTimingStats = true;
        var result = BuildPipeline.BuildPlayer(new[] { scene }, "Builds/MirrorCheck.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        AssetDatabase.DeleteAsset(scene);
        Debug.Log(result.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? "MIRROR PLAYER BUILT" : "PLAYER FAILED");
    }
}
