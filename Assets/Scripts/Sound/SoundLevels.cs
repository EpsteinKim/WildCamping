using UnityEngine;

/// The four volume settings, 0..1. A settings screen sets them; everything that sounds follows at once.
public static class SoundLevels
{
    static float music = 1, ambience = 1, effects = 1;

    public static float Master { get => AudioListener.volume; set => AudioListener.volume = Mathf.Clamp01(value); }
    public static float Music { get => music; set => music = Mathf.Clamp01(value); }
    public static float Ambience { get => ambience; set => ambience = Mathf.Clamp01(value); }
    public static float Effects { get => effects; set => effects = Mathf.Clamp01(value); }
}
