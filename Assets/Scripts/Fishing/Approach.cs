using System;
using UnityEngine;

/// Where a fish comes from to take a nymph. The nymph drifts near the bottom, so the fish holding there need not rise or travel: it is looked for
/// along the drift line close by, at the nymph's depth, in water a fly would be too shallow for. Dry flies and lures keep Angler.Come's own rule.
public static class Approach
{
    public const float Near = 0.8f, Shallowest = 0.2f; // metres: how far along the drift line, the least depth of water it comes from

    /// A place up or down the drift line within Near of the nymph, a little to either side, in water at least Shallowest deep; null when there is none.
    public static Vector3? Nymph(Vector3 bait, float water, Vector3 flow, Func<Vector3, float> ground, Func<float> random)
    {
        var along = new Vector3(flow.x, 0, flow.z);
        along = along.sqrMagnitude > 1e-6f ? along.normalized : Vector3.forward;
        var aside = Vector3.Cross(Vector3.up, along);
        for (int i = 0; i < 16; i++)
        {
            var from = bait + along * ((random() * 2 - 1) * Near) + aside * ((random() * 2 - 1) * 0.3f);
            float bed = ground(from);
            if (bed > water - Shallowest) continue;
            from.y = Mathf.Clamp(bait.y, bed + 0.08f, water - 0.1f); // at the nymph's depth, off the stones
            return from;
        }
        return null;
    }
}
