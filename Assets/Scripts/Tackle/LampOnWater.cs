using UnityEngine;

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
