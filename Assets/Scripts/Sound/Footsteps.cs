using System;
using UnityEngine;

/// Steps by what lies under the feet, how fast they go and how deep the water is. Sits on the player.
[RequireComponent(typeof(CharacterController))]
public class Footsteps : MonoBehaviour
{
    /// In the order of the ground's layers; the names are those of the layers.
    [Serializable] public class Surface { public string name; public AudioClip[] steps; }
    public Surface[] surfaces;
    public AudioClip[] water, log;
    public Terrain ground;

    CharacterController body;
    Vector3 before;
    float walked, aloft, fall;
    int foot = 1;
    /// Where in the stride the feet are, 0 to 2: the right foot comes down at 0, the left at 1. And metres a second, 0 off the ground.
    public float Stride => walked + (foot > 0 ? 0 : 1);
    public float Pace { get; private set; }

    void Start()
    {
        body = GetComponent<CharacterController>();
        before = transform.position;
    }

    void LateUpdate()
    {
        var moved = transform.position - before;
        before = transform.position;
        Pace = 0;
        if (!body.enabled || Time.deltaTime <= 0) return;
        if (!body.isGrounded)
        {
            aloft += Time.deltaTime;
            fall = Mathf.Min(fall, moved.y / Time.deltaTime);
            return;
        }
        if (aloft > 0.2f && fall < -1.5f)
        {
            // Both feet at once.
            float hard = Mathf.Clamp(-fall / 7, 0.4f, 1.3f);
            Step(hard, 0.92f);
            Step(hard * 0.7f, 0.98f);
            walked = 0;
        }
        aloft = fall = 0;

        float way = new Vector2(moved.x, moved.z).magnitude, speed = way / Time.deltaTime;
        if (way > 2) return; // moved by something else than the feet
        Pace = speed;
        if (speed < 0.3f) { walked = Mathf.Max(walked, 0.5f); return; } // the first step comes soon after setting off
        // Longer strides when running: 2 steps a second walking, 2.9 running.
        walked += way / Mathf.Lerp(0.59f, 2.62f, speed / 8);
        if (walked < 1) return;
        walked -= 1;
        Step(Mathf.Lerp(0.35f, 1, speed / 8), Mathf.Lerp(0.97f, 1.04f, speed / 8));
    }

    void Step(float volume, float pitch)
    {
        foot = -foot;
        var at = transform.position + transform.right * (foot * 0.13f);
        float depth = WaterLevel.Still(transform.position) - transform.position.y;
        float wet = Mathf.InverseLerp(-0.06f, 0.12f, depth);
        // At the waterline the stones are wet: a little water in every step.
        float edge = depth is > -0.3f and <= -0.06f ? Mathf.InverseLerp(-0.3f, -0.06f, depth) : 0;
        if (edge > 0) Voices.Play(water, at, volume * 0.3f * edge, 2, pitch * 1.3f);
        if (wet > 0) Voices.Play(water, at, volume * wet * Mathf.Lerp(0.8f, 1.2f, depth), 2, pitch * Mathf.Lerp(1.08f, 0.8f, depth / 0.9f));
        if (wet > 0) Stream.Splash(at, volume);
        else if (Stream.Damp > 0) Voices.Play(water, at, volume * 0.22f * Stream.Damp, 2, pitch * 1.45f); // shoes full of water
        float dry = volume * (1 - wet);
        if (dry <= 0) return;

        // Boulders, dead wood and camp things lie on top of the painted ground.
        if (Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out var hit, 0.8f, ~0, QueryTriggerInteraction.Ignore) && hit.collider is not TerrainCollider)
        {
            string what = hit.collider.name.ToLowerInvariant();
            // Lying trunks and camp wood knock; the earth of a root plate and the rest are forest floor.
            if (what.Contains("fir") || what.Contains("log") || what.Contains("trunk") || what.Contains("wood") || what.Contains("stump")) Voices.Play(log, at, dry, 2, pitch);
            else Voices.Play(Named(what.StartsWith("rock") ? "rock" : "forest"), at, dry, 2, pitch);
            return;
        }
        var data = ground.terrainData;
        var local = transform.position - ground.transform.position;
        int x = (int)(local.x / data.size.x * data.alphamapWidth), z = (int)(local.z / data.size.z * data.alphamapHeight);
        var paint = data.GetAlphamaps(Mathf.Clamp(x, 0, data.alphamapWidth - 1), Mathf.Clamp(z, 0, data.alphamapHeight - 1), 1, 1);
        // Where two grounds mix, both are heard.
        float soft = 0;
        for (int i = 0; i < paint.GetLength(2); i++)
        {
            if (paint[0, 0, i] > 0.25f) Voices.Play(Named(data.terrainLayers[i].name), at, dry * Mathf.Sqrt(paint[0, 0, i]), 2, pitch);
            if (data.terrainLayers[i].name is "grass" or "forest") soft += paint[0, 0, i];
        }
        // Soaked grass and forest floor give a soft wet squelch under the sole, drying as the ground dries (Weather.Wet).
        float soaked = Weather.Now.Wet * Mathf.Clamp01(soft);
        if (soaked > 0.05f) Voices.Play(water, at, dry * 0.3f * soaked, 2, pitch * 1.5f);
    }

    AudioClip[] Named(string name) => Array.Find(surfaces, s => s.name == name)?.steps ?? Array.Empty<AudioClip>();
}
