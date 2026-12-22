using UnityEngine;

/// The wheel in whole steps for choosing things one by one (a fly, the float or the lead, a photograph, a chore's notch). Told apart by their
/// shape in time, not their size: a mouse notch is a frame with scroll after a frame without, and is a step at once, however fast the wheel
/// is rolled. Two fingers on a trackpad scroll in every frame, and a Mac lets it glide on after they leave: such a stream is gathered, and gives
/// a step for each `Gesture` of it, the first one at a notch's worth.
public class WheelSteps
{
    public const float Notch = 1, Gesture = 8; // scroll units
    float sum;
    bool before; // the frame before had scroll
    bool stepped; // this stream has given its first step

    /// This frame's scroll (`raw`, up positive): -1, 0 or 1.
    public int Step(float raw)
    {
        bool had = before;
        before = raw != 0;
        if (raw == 0) { (sum, stepped) = (0, false); return 0; }
        if (!had) { (sum, stepped) = (0, false); if (Mathf.Abs(raw) >= Notch) { stepped = true; return raw > 0 ? 1 : -1; } } // a notch
        if (sum != 0 && Mathf.Sign(raw) != Mathf.Sign(sum)) (sum, stepped) = (0, false); // turned back
        sum += raw;
        float need = stepped ? Gesture : Notch;
        if (Mathf.Abs(sum) < need) return 0;
        int way = sum > 0 ? 1 : -1;
        (sum, stepped) = (0, true);
        return way;
    }
}
