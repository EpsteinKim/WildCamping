using System.Collections.Generic;
using UnityEngine;

/// A trickle that runs into still water: it keeps the water stirred where it enters, and fish wait there for what it brings.
public class Rill : MonoBehaviour
{
    public static readonly List<Vector3> Mouths = new();
    public AudioClip trickle;
    Rings rings;
    Transform eye;
    float wait;

    AudioSource sound;

    void Start()
    {
        if (trickle) sound = Voices.Source("Rill", transform, trickle, 1.2f);
    }

    void OnEnable() => Mouths.Add(transform.position);
    void OnDisable() => Mouths.Remove(transform.position);

    void Update()
    {
        // Heard from a few steps, by the ambience setting, and resting when nobody is near.
        if (sound) Voices.Run(sound, eye && (eye.position - transform.position).sqrMagnitude < 30 * 30 ? 0.45f * SoundLevels.Ambience : 0);
        if ((wait -= Time.deltaTime) > 0) return;
        wait = Random.Range(0.45f, 0.8f);
        if (!eye) eye = Camera.main ? Camera.main.transform : null;
        if (!eye || (eye.position - transform.position).sqrMagnitude > 45 * 45) return;
        rings ??= FindAnyObjectByType<Wildlife>()?.Get<Rings>();
        rings?.Drop(transform.position + (Vector3)(Random.insideUnitCircle * 0.25f), Random.Range(0.5f, 0.9f), 0.22f);
    }

    /// Metres to the nearest mouth, the brook's taken as one too, where a trickle counts as if it were twice as far.
    public static float Far(Vector3 p)
    {
        float far = Vector2.Distance(new Vector2(p.x, p.z), Brook.Mouth);
        foreach (var m in Mouths) far = Mathf.Min(far, 2 * Vector2.Distance(new Vector2(p.x, p.z), new Vector2(m.x, m.z)));
        return far;
    }
}
