using UnityEngine;
using UnityEngine.Rendering;

/// A faint ring round the moon on the night before rain, seen through the high thin cloud that spreads ahead of it (Tomorrow.Rain, Weather.High).
/// A lens flare of one soft ring on the moon's light; nothing on other nights.
[RequireComponent(typeof(LensFlareComponentSRP))]
public class MoonHalo : MonoBehaviour
{
    LensFlareComponentSRP flare;
    float shown;

    void Awake() => flare = GetComponent<LensFlareComponentSRP>();

    void Update()
    {
        double clock = Save.Clock();
        float want = Tomorrow.Rain(clock) && Weather.Now.Rain == 0 ? Mathf.Clamp01((Weather.Now.High - 0.25f) / 0.25f) * (1 - Weather.Now.Cloud) : 0;
        shown = Mathf.MoveTowards(shown, want, Time.deltaTime * 0.02f);
        flare.intensity = 2.5f * shown;
        if (flare.enabled != shown > 0.001f) flare.enabled = shown > 0.001f;
    }
}
