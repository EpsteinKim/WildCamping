using UnityEngine;

/// Where a landing net held from the bank reaches the water.
public static class NetReach
{
    const float MostBend = 0.55f, Steepest = 0.97f;

    /// The middle of the hoop at the top of the water (`rim` its height), a pole's length from the hand at `grip`, out along `level`; null where it
    /// cannot reach. Up to 0.55 m the angler bends and the hand goes lower (`bend`), so that from a rock 0.8 m over the water it still reaches.
    public static Vector3? Hoop(Vector3 grip, float rim, Vector3 level, float pole, out float bend)
    {
        bend = Mathf.Clamp(grip.y - rim - 0.85f * pole, 0, MostBend);
        grip.y -= bend;
        float drop = (grip.y - rim) / pole;
        if (drop is < 0.1f or > Steepest) return null; // the water out of reach below, or the angler standing in it to the chest
        var at = grip + level * (pole * Mathf.Sqrt(1 - drop * drop));
        at.y = rim;
        return at;
    }
}
