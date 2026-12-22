using System.Collections;
using UnityEngine;

/// The water by a lantern set at the water at night (Lamplight): now and then a moth falls on it, and a small fish may come up under it.
/// Sparse, and only within earshot. Holding.Prowl calls Slash when a predator rushes the small fish at the edge of the light.
public class NightWater : MonoBehaviour
{
    public AudioClip[] moths;

    Transform eye;
    Rings rings;
    float next = 12;

    void Start()
    {
        eye = Camera.main.transform;
    }

    void Update()
    {
        if ((next -= Time.deltaTime) > 0 || Lamplight.At is not { } light) return;
        next = Random.Range(8f, 25f);
        // Moths stay down in a still night; a wind takes them away.
        if ((light - eye.position).sqrMagnitude > 40 * 40 || Wind.Force > 5.5f || Weather.Now.Rain > 0.05f) return;
        for (int i = 0; i < 6; i++)
        {
            // Out over the water the lantern faces, where its light falls.
            var p = light + Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * Lamplight.Toward * Random.Range(1.2f, 4f);
            float level = Wildlife.Still(p);
            var ground = Terrain.activeTerrain;
            if (!ground || ground.SampleHeight(p) + ground.transform.position.y > level - 0.1f) continue; // must be on water, the lake's or the tarn's
            if (!Lull.Take()) { next = Random.Range(3f, 8f); return; }
            p.y = level;
            rings ??= FindAnyObjectByType<Wildlife>()?.Get<Rings>();
            Voices.Play(moths, p, 0.3f, 0.8f, 0.8f, 0.1f, true); // its wings beating on the surface
            rings?.Drop(p, 0.3f, 0.15f);
            if (Random.value < 0.5f) StartCoroutine(Taken(p));
            return;
        }
    }

    IEnumerator Taken(Vector3 at)
    {
        yield return new WaitForSeconds(Random.Range(0.6f, 3f));
        if (Lull.Busy) yield break; // a fish at the bait: no small water sounds beside the float
        FishWater.Say(FishWater.Mark.Dimple, at, Random.Range(0.03f, 0.1f), 0.8f);
        rings?.Drop(at, 0.6f, 0.3f);
    }

    /// A predator slashes into the small fish at the edge of the light: sharper and further-carrying than a rise, by its kind and weight.
    public static void Slash(Vector3 at, float kg, string model) => FishWater.Say(FishWater.Mark.Burst, at, kg, 0.8f, true, 1.3f, model);
}
