using UnityEngine;

/// How a stuck hook comes out. It went in along the pull that set it, so it comes out against that pull, and only when pulled.
public static class Snag
{
    /// `way` and `caught`: from the hook to the rod tip, flat, now and when it caught. `above`: how high the tip is over the hook.
    /// A fork of sunken wood holds from more sides than a stone does.
    public static bool Slips(Vector3 way, Vector3 caught, float above, float pull, bool wood)
    {
        if (pull < 1) return false; // a slack line moves nothing down there
        return way.magnitude < 0.7f * above || Vector3.Angle(way, caught) > (wood ? 70 : 55);
    }

    /// Seconds a rig thrown has hung still. After two it counts as come down, whatever holds it, or it could never be wound in again.
    public static float Still(float seconds, float moved, float dt) => moved < 0.05f * dt ? seconds + dt : 0;
}
