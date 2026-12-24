using UnityEngine;

/// The lantern's light on the water it stands by: one more point light, without shadows, held a step out over the water,
/// so the shallows glow. Not lower: a hand above the water it burned a pool of its own into the bed, away from any lamp. Only while Lamplight.At holds.
public class LampOnWater : MonoBehaviour
{
    public Light glow;

    void Update()
    {
        if (!glow) return;
        var at = Lamplight.At;
        if (glow.enabled != at.HasValue) glow.enabled = at.HasValue;
        if (at is { } p) glow.transform.position = new Vector3(p.x, Wildlife.Still(p) + 0.9f, p.z) + Lamplight.Toward * 2.2f;
    }
}
