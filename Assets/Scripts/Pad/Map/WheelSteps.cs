using UnityEngine;

/// The wheel in whole steps for choosing things one by one (a fly, a lure, a photograph, a chore's notch). A mouse wheel's notch is one step,
/// as before. Two fingers on a trackpad send a stream of small amounts, and a Mac lets it glide on after the fingers leave: counted as it came,
/// one swipe raced through the box. Here a stream gives one step for its first notch's worth and then one for every `Gesture` more.
public class WheelSteps
{
    public const float Notch = 1, Gesture = 8, Pause = 0.15f; // scroll units; scroll units; seconds without scroll that end a stream
    float sum, last = -99;
    bool streaming;

    /// This frame's scroll (`raw`, up positive) at time `now`: -1, 0 or 1.
    public int Step(float raw, float now)
    {
        if (raw == 0) { if (now - last > Pause) (sum, streaming) = (0, false); return 0; }
        if (now - last > Pause) (sum, streaming) = (0, false);
        last = now;
        if (sum != 0 && Mathf.Sign(raw) != Mathf.Sign(sum)) (sum, streaming) = (0, false); // turned back: a new stream
        sum += raw;
        float need = streaming ? Gesture : Notch;
        if (Mathf.Abs(sum) < need) return 0;
        int way = sum > 0 ? 1 : -1;
        (sum, streaming) = (0, true);
        return way;
    }
}
