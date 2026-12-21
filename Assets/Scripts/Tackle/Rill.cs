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

    void Start()
    {
        if (trickle) Voices.Run(Voices.Source("Rill", transform, trickle, 1.2f), 0.45f);
    }

    void OnEnable() => Mouths.Add(transform.position);
    void OnDisable() => Mouths.Remove(transform.position);

    void Update()
    {
        if ((wait -= Time.deltaTime) > 0) return;
        wait = Random.Range(0.45f, 0.8f);
        if (!eye) eye = Camera.main ? Camera.main.transform : null;
        if (!eye || (eye.position - transform.position).sqrMagnitude > 45 * 45) return;
        rings ??= FindAnyObjectByType<Wildlife>()?.Get<Rings>();
        rings?.Drop(transform.position + (Vector3)(Random.insideUnitCircle * 0.25f), Random.Range(0.6f, 1.1f), 0.35f);
    }

    /// Metres to the nearest mouth, the brook's taken as one too, where a trickle counts as if it were twice as far.
    public static float Far(Vector3 p)
    {
        float far = Vector2.Distance(new Vector2(p.x, p.z), Brook.Mouth);
        foreach (var m in Mouths) far = Mathf.Min(far, 2 * Vector2.Distance(new Vector2(p.x, p.z), new Vector2(m.x, m.z)));
        return far;
    }
}
