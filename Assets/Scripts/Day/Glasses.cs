using UnityEngine;

/// Polarised glasses: they take the sky's mirror off the water one looks down on (Polar.hlsl), and tint the whole picture a little. Day moves them on and off.
public static class Glasses
{
    const float Seconds = 0.5f;
    static readonly int polar = Shader.PropertyToID("_Polar");
    static readonly Color Lens = new(0.94f, 0.91f, 0.865f);

    /// Set it, and they go on or off over half a second.
    public static bool Worn;
    static float gone; // 0 off to 1 on, evenly
    static float shown;

    /// 0 off, 1 on.
    public static float On
    {
        get => shown;
        set { gone = Mathf.Clamp01(value); float to = Mathf.SmoothStep(0, 1, gone); if (to != shown) Shader.SetGlobalFloat(polar, shown = to); }
    }
    public static Color Tint => Color.Lerp(Color.white, Lens, shown);

    public static void Tick(float dt) { if (gone != (Worn ? 1 : 0)) On = Mathf.MoveTowards(gone, Worn ? 1 : 0, dt / Seconds); }

    // Statics outlive a stop of play in the editor, and the shader's value with them.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Off() { Worn = false; gone = shown = 0; Shader.SetGlobalFloat(polar, 0); }
}
