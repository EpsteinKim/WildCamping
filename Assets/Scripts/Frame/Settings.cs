using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// What the player has set, remembered in settings.json. Change a value, then call Apply.
public static class Settings
{
    [Serializable]
    public class Values
    {
        public float sensitivity = 1, fieldOfView = 65, headMovement = 1;
        public float master = 1, music = 1, ambience = 1, effects = 1;
        public float padSensitivity = 1, rumble = 1; // the right stick; the pad's motors, 0 is off
        public bool invertY;
        public int quality = 1, frameLimit = 60; // frames a second, or 0: as the display refreshes (Pace)
        public int guide = 2; // markers, outlines and what to do next: 0 off, 1 little, 2 all
    }

    public static Values Now { get; private set; } = new();

    /// 0 to 1: how much of any sway, bob, roll or shake of the view to use.
    public static float HeadMovement => Now.headMovement;

    /// Turns slower through a long lens.
    public static float Steady = 1;

    /// Mouse and right stick movement since the last frame in degrees: x to the right, y up.
    public static Vector2 Look()
    {
        var d = Controls.Look(Now.sensitivity * Steady, Now.padSensitivity * Steady);
        return Now.invertY ? new Vector2(d.x, -d.y) : d;
    }

    // By quality. Width against 67% of 1440p, the size the game is tuned for; metres of shadow; metres of grass.
    /// Shadow maps of the sun and moon. Three instead of four: the same near shadows, about 0.4 ms less in the deep forest (2026-12-21); FarShadows draws the last one every other frame.
    public const int Cascades = 3;
    static readonly float[] Detail = { 0.8f, 1, 1.25f }, Shadows = { 450, 900, 1300 }, Grass = { 35, 55, 75 };

    static string Path => System.IO.Path.Combine(Save.Folder, "settings.json");
    static Volume shadows;

    public static void Load()
    {
        Now = new Values();
        try { if (File.Exists(Path)) JsonUtility.FromJsonOverwrite(File.ReadAllText(Path), Now); }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { Debug.LogWarning(e.Message); Now = new Values(); }
        Now.sensitivity = Mathf.Clamp(Now.sensitivity, 0.2f, 3);
        Now.fieldOfView = Mathf.Clamp(Now.fieldOfView, 50, 85);
        Now.headMovement = Mathf.Clamp01(Now.headMovement);
        Now.padSensitivity = Mathf.Clamp(Now.padSensitivity, 0.2f, 3);
        Now.rumble = Mathf.Clamp01(Now.rumble);
        Now.quality = Mathf.Clamp(Now.quality, 0, 2);
        Now.guide = Mathf.Clamp(Now.guide, 0, 2);
        if (Now.frameLimit is not (0 or 30 or 60 or 120)) Now.frameLimit = 60;
    }

    public static void Remember() => Save.WriteSafely(Path, JsonUtility.ToJson(Now, true));

    public static void Apply()
    {
        SoundLevels.Master = Now.master;
        SoundLevels.Music = Now.music;
        SoundLevels.Ambience = Now.ambience;
        SoundLevels.Effects = Now.effects;
        paced = -1; // Pace sets the clock anew
        // A check or bench: as before, the limiter once, here, and left as the check then sets it (Pace does not touch it).
        if (Automated) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = Now.frameLimit > 0 ? Now.frameLimit : 60; }
        var cam = Camera.main;
        if (!cam.usePhysicalProperties) cam.fieldOfView = Now.fieldOfView * Steady; // as narrow as it was, if set during fine work
        GroundCover.Reach = Grass[Now.quality];
        if (!shadows)
        {
            shadows = new GameObject("Shadow distance").AddComponent<Volume>();
            shadows.priority = 10;
            shadows.profile.Add<HDShadowSettings>();
        }
        if (shadows.profile.TryGet(out HDShadowSettings s))
        {
            s.maxShadowDistance.Override(Shadows[Now.quality]);
            s.cascadeShadowSplitCount.Override(Cascades);
            s.cascadeShadowSplit0.Override(18f / Shadows[Now.quality]); // metres of the sharpest map: at 45 a trunk's shadow at one's feet was a smear
        }
        Fit(cam.pixelWidth, cam.pixelHeight);
    }

    /// How the frames are clocked, each frame (Frame.Update). Uncapped, frames pile up on the GPU and arrive unevenly (3 to 60 ms); capped
    /// they are all 17 ms. Unity's limiter sleeps to its rate and on this Mac overshoots: 60 came to 58 with frames of 17 to 19 ms while
    /// the work took 5 (bench -uncapped, 2027-01-02). "화면에 맞춤" (0) waits for the display instead. Only
    /// once a few frames are drawn, while the window has the focus, and never in a check or bench run: drawn so in a window that cannot be
    /// seen the game stood before its first frame. Otherwise the limiter at 60.
    public static void Pace()
    {
        if (Automated) return;
        bool fit = Now.frameLimit == 0 && Time.frameCount > 10 && Application.isFocused;
        // Every Nth refresh with N the whole number of sixtieths: 120 Hz draws every 2nd (60), 60 every one; a 100 Hz display (this Mac's window
        // reported 100) every one (100), where rounding would have made it 50.
        int want = fit ? Mathf.Max(1, Mathf.FloorToInt((float)Screen.currentResolution.refreshRateRatio.value / 60 + 0.05f)) : 0;
        if (want == paced) return;
        paced = want;
        QualitySettings.vSyncCount = want;
        Application.targetFrameRate = want > 0 ? -1 : Now.frameLimit > 0 ? Now.frameLimit : 60;
    }
    static int paced = -1;
    /// A check or a bench runs this game: it keeps to the limiter.
    static readonly bool Automated = Application.isBatchMode || Array.Exists(Environment.GetCommandLineArgs(), a => a.EndsWith("check") || a is "-bench" or "-survey" or "-dispatch" or "-vsync");

    /// The percentage of each side to render, so that any display costs about what 1440p at 67% does.
    public static float Percentage(int width, int height, int quality) =>
        Mathf.Clamp(67 * Detail[quality] * Mathf.Sqrt(2560f * 1440 / Mathf.Max(1, width * height)), 25, 100);

    /// Also to be called when the size of the picture changes.
    public static void Fit(int width, int height)
    {
        var asset = (HDRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var s = asset.currentPlatformRenderPipelineSettings;
        float wanted = Percentage(width, height, Now.quality);
        // Setting it rebuilds the whole pipeline, so only for a real change.
        if (Mathf.Abs(s.dynamicResolutionSettings.forcedPercentage - wanted) < 0.5f) return;
        s.dynamicResolutionSettings.forcedPercentage = wanted;
        asset.currentPlatformRenderPipelineSettings = s;
    }

    public static bool FullScreen
    {
        get => Screen.fullScreen;
        set
        {
            var display = Screen.mainWindowDisplayInfo;
            if (value) Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(display.width * 3 / 4, display.height * 3 / 4, FullScreenMode.Windowed);
        }
    }
}
