using UnityEngine;

/// The head bent closer over fine work, seen as a narrower view: how much narrower it is now. Camper puts it on the camera.
public class Closer
{
    const float Most = 0.36f, Seconds = 0.7f;
    float bent;

    /// Any of it left, even if the player's setting hides it.
    public bool On => bent > 0;

    /// One frame. `head` is the player's setting for movements of the head, 0 to 1: at 0 the view stays as it is. Returns the share of the player's own field of view to show; exactly 1 when it is over.
    public float Tick(bool fine, float head, float dt)
    {
        bent = Mathf.MoveTowards(bent, fine ? 1 : 0, dt / Seconds);
        return 1 - Most * Mathf.Clamp01(head) * Mathf.SmoothStep(0, 1, bent);
    }

    public void Drop() => bent = 0;
}
