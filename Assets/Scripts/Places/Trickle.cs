using UnityEngine;

/// The pond's overflow: ripples slide down the wet rock, and from afar daylight flashes on it here and there.
public class Trickle : MonoBehaviour
{
    public Light sun;
    public Renderer[] sparks;

    const float Glare = 8;
    static readonly int Tint = Shader.PropertyToID("_UnlitColor");
    Material skin;
    MaterialPropertyBlock block;

    void Start() => skin = GetComponent<MeshRenderer>().material;
    void OnDestroy() => Destroy(skin);

    void LateUpdate()
    {
        skin.SetTextureOffset("_BaseColorMap", new Vector2(0, -Time.time * 0.35f % 1));
        Sparkle(Camera.main.transform.position, Time.time);
    }

    public void Sparkle(Vector3 eye, float t)
    {
        block ??= new MaterialPropertyBlock();
        float day = sun.isActiveAndEnabled ? Mathf.InverseLerp(-0.02f, -0.12f, sun.transform.forward.y) : 0;
        for (int i = 0; i < sparks.Length; i++)
        {
            var at = sparks[i].transform.position;
            float away = Vector3.Distance(eye, at);
            // Close by the ripples themselves glitter.
            float flash = day * Mathf.InverseLerp(50, 130, away) * Mathf.Pow(Mathf.Clamp01(Mathf.PerlinNoise(t * 1.3f, i * 7.7f + 0.5f) * 1.8f), 3);
            sparks[i].enabled = flash > 0.02f;
            if (!sparks[i].enabled) continue;
            sparks[i].transform.localScale = Vector3.one * away * 0.008f;
            sparks[i].transform.rotation = Quaternion.LookRotation(at - eye);
            // Unlit colour ignores exposure, so this is screen brightness: a little over white.
            block.SetColor(Tint, new Color(Glare, Glare * 0.95f, Glare * 0.85f, flash));
            sparks[i].SetPropertyBlock(block);
        }
    }
}
