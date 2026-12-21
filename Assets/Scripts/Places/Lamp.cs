using UnityEngine;

/// The lantern at the hut: burns from dusk to dawn and shows across the lake.
public class Lamp : MonoBehaviour
{
    public Light sun, flame;
    public Renderer wick, halo;

    static readonly int Emissive = Shader.PropertyToID("_EmissiveColor"), Tint = Shader.PropertyToID("_UnlitColor");
    /// Their own materials: touching a renderer itself every frame makes the engine sort every tree again.
    Material ember, glare;
    float candela;

    void OnDestroy() { Destroy(ember); Destroy(glare); }

    void LateUpdate()
    {
        // Light.forward.y is minus the sine of the sun's height; lit below about 5 degrees.
        float dusk = !sun.isActiveAndEnabled ? 1 : Mathf.InverseLerp(-0.09f, -0.02f, sun.transform.forward.y);
        Show(dusk, Camera.main.transform.position, Time.time);
    }

    public void Show(float night, Vector3 eye, float t)
    {
        if (!ember)
        {
            wick.sharedMaterial = ember = new Material(wick.sharedMaterial);
            halo.sharedMaterial = glare = new Material(halo.sharedMaterial);
        }
        if (candela == 0) candela = flame.intensity;
        float burn = night * (0.9f + 0.1f * Mathf.PerlinNoise(t * 3, 0.5f) - 0.12f * Mathf.Max(0, Mathf.PerlinNoise(t * 0.8f, 7) - 0.7f));
        bool burns = burn > 0.01f;
        if (halo.enabled != burns) flame.enabled = wick.enabled = halo.enabled = burns;
        if (!burns) return;
        flame.intensity = candela * burn;
        ember.SetColor(Emissive, new Color(1, 0.5f, 0.16f) * 900 * burn);
        // The flame itself is far below a pixel across the lake; its glare is what the eye sees.
        float away = Vector3.Distance(eye, halo.transform.position);
        halo.transform.localScale = Vector3.one * Mathf.Max(0.13f, away * 0.011f);
        halo.transform.rotation = Quaternion.LookRotation(halo.transform.position - eye);
        glare.SetColor(Tint, new Color(1, 0.56f, 0.22f, burn * Mathf.Lerp(0.15f, 1, away / 60) * Mathf.Exp(-away * Weather.Now.Rain / 900)));
    }
}
