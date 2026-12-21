using System.Collections;
using UnityEngine;

/// The water by a lit lantern at night: now and then a moth falls on it, and a small fish may come up under it. Sparse, and only
/// within earshot. Slash is for whatever hunts at the edge of the light (the fish's own behaviour calls it, with rings of its own).
public class NightWater : MonoBehaviour
{
    public AudioClip[] moths;

    Lantern lantern;
    Transform eye;
    Rings rings;
    float next = 12;

    void Start()
    {
        lantern = FindAnyObjectByType<Lantern>();
        eye = Camera.main.transform;
    }

    void Update()
    {
        if (!lantern || !lantern.flame.enabled || !Day.IsNight || (next -= Time.deltaTime) > 0) return;
        next = Random.Range(8f, 25f);
        var light = lantern.lantern.position;
        // Moths stay down in a still night; a wind takes them away.
        if ((light - eye.position).sqrMagnitude > 40 * 40 || Wind.Force > 5.5f || Weather.Now.Rain > 0.05f) return;
        for (int i = 0; i < 6; i++)
        {
            var off = Random.insideUnitCircle.normalized * Random.Range(1.2f, 4f);
            var p = new Vector3(light.x + off.x, 0, light.z + off.y);
            if (Landscape.ShoreDistance(p.x, p.z) > -0.4f) continue; // must be on water
            p.y = WaterLevel.Still(p);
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
        FishWater.Say(FishWater.Mark.Dimple, at, Random.Range(0.03f, 0.1f), 0.8f);
        rings?.Drop(at, 0.6f, 0.3f);
    }

    /// A predator slashes into the small fish at the edge of the light: sharper and further-carrying than a rise, by its kind and weight.
    public static void Slash(Vector3 at, float kg, string model) => FishWater.Say(FishWater.Mark.Burst, at, kg, 0.8f, true, 1.3f, model);
}
