using UnityEngine;

/// A lantern lit and set down by the water at night, as night anglers do: where it stands, for the fish (Lies.LampEdge) and for anyone else who asks.
public static class Lamplight
{
    static Lantern lantern;
    static float checkedAt = -9;
    static Vector3? at;
    static bool set;
    /// It burns by the water, set down there, at whatever hour.
    public static bool Set { get { _ = At; return set; } }
    /// Level, from the lantern towards the water it stands by.
    public static Vector3 Toward { get; private set; }

    /// The lantern's place, or null when it is carried, in the boat, out, left burning low, not by water or it is day.
    public static Vector3? At
    {
        get
        {
            if (Time.time - checkedAt < 0.5f) return at;
            checkedAt = Time.time;
            if (!lantern) lantern = Object.FindAnyObjectByType<Lantern>();
            set = lantern && lantern.flame && lantern.flame.enabled && !lantern.Busy && !lantern.Low && !lantern.lantern.GetComponentInParent<Boat>() && ByWater(lantern.lantern.position);
            at = set && Night ? lantern.lantern.position : null;
            return at;
        }
    }

    /// The lantern while it burns, wherever it is.
    public static Lantern Lit { get { if (!lantern) lantern = Object.FindAnyObjectByType<Lantern>(); return lantern && lantern.flame && lantern.flame.enabled ? lantern : null; } }

    /// The lake's own ground: Terrain.activeTerrain is the distant mountains, under water everywhere here.
    public static Terrain Land => lantern.GetComponent<Camper>().ground;

    static bool Night => Save.Clock() % 24 is > 20.5 or < 4.8;

    /// Water within a step of it, as the player sees the edge; the lit water to fish is found out along that way (Lies.LampWater).
    static bool ByWater(Vector3 p)
    {
        float level = Wildlife.Still(p);
        if (Mathf.Abs(p.y - level) > 1.5f) return false;
        var ground = Land;
        if (!Lies.LampWater(q => level - (ground.SampleHeight(q) + ground.transform.position.y), p, out var toward, out var spot)) return false;
        (Toward, Water) = (toward, new Vector3(spot.x, level, spot.z));
        return true;
    }

    /// The lit water deep enough for fish, on the water's surface: where they gather (Wildlife.LampOnWater) and the bites come.
    public static Vector3 Water { get; private set; }

    /// How much of the lit edge a place on the water is in, 0 to 1.
    public static float Edge(Vector3 p) => At is { } lamp ? Lies.LampLit(lamp, Water, p) : 0;
}
