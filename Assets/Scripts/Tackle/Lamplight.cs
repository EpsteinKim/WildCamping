using UnityEngine;

/// A lantern lit and set down by the water at night, as night anglers do: where it stands, for the fish (Lies.LampEdge) and for anyone else who asks.
public static class Lamplight
{
    static Lantern lantern;
    static float checkedAt = -9;
    static Vector3? at;
    /// Level, from the lantern towards the water it stands by.
    public static Vector3 Toward { get; private set; }

    /// The lantern's place, or null when it is carried, out, not by water or it is day.
    public static Vector3? At
    {
        get
        {
            if (Time.time - checkedAt < 0.5f) return at;
            checkedAt = Time.time;
            if (!lantern) lantern = Object.FindAnyObjectByType<Lantern>();
            at = lantern && lantern.flame && lantern.flame.enabled && !lantern.Busy && Night && ByWater(lantern.lantern.position) ? lantern.lantern.position : null;
            return at;
        }
    }

    static bool Night => Save.Clock() % 24 is > 20.5 or < 4.8;

    static bool ByWater(Vector3 p)
    {
        float level = Wildlife.Still(p);
        if (Mathf.Abs(p.y - level) > 1.5f) return false;
        var ground = Terrain.activeTerrain;
        if (!ground) return false;
        for (int i = 0; i < 12; i++)
        {
            var q = p + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * 2.5f;
            if (ground.SampleHeight(q) + ground.transform.position.y < level - 0.2f) { Toward = q - p; Toward = new Vector3(Toward.x, 0, Toward.z).normalized; return true; }
        }
        return false;
    }

    /// How much of the lit edge a place on the water is in, 0 to 1.
    public static float Edge(Vector3 p) => At is { } lamp ? Lies.LampEdge(new Vector2(p.x - lamp.x, p.z - lamp.z).magnitude) : 0;
}

/// The lantern's light on the water it stands by: one more point light, without shadows, held a step out over the water and a hand above it,
/// so the surface carries a warm streak and the shallows under it glow. Only while Lamplight.At holds.
public class LampOnWater : MonoBehaviour
{
    public Light glow;

    void Update()
    {
        if (!glow) return;
        var at = Lamplight.At;
        if (glow.enabled != at.HasValue) glow.enabled = at.HasValue;
        if (at is { } p) glow.transform.position = new Vector3(p.x, Wildlife.Still(p) + 0.45f, p.z) + Lamplight.Toward * 2.2f;
    }
}
