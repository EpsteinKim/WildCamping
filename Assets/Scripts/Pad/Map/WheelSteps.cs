using UnityEngine;

/// The wheel in whole steps for choosing things one by one (a fly, the float or the lead, a photograph, a chore's notch). Told apart by their
/// shape in time, not their size: a mouse notch is a frame with scroll after a frame without, and is a step at once, however fast the wheel
/// is rolled. Two fingers on a trackpad scroll in every frame, and a Mac lets it glide on after they leave: such a stream is gathered, and gives
/// a step for each `Gesture` of it, the first one at a notch's worth. A wheel rolled slowly may report a notch as less than one (the Mac's
/// acceleration): scroll of any size after `Quiet` of none is a step too; a glide thins out with gaps shorter than that, and gives none.
public class WheelSteps
{
    public const float Notch = 1, Gesture = 8, Quiet = 0.2f, Empty = 0.014f; // scroll units; scroll units; seconds; less than a frame at 60 a second
    float lastScroll = -99;
    float sum;
    bool before; // the frame before had scroll
    bool stepped; // this stream has given its first step

    /// This frame's scroll (`raw`, up positive) at time `now`: -1, 0 or 1.
    public int Step(float raw, float now)
    {
        // Over 60 frames a second a trackpad's scroll leaves frames empty in the middle of a swipe: they are no gap.
        if (raw == 0 && now - lastScroll < Empty) return 0;
        bool had = before;
        before = raw != 0;
        if (raw == 0) { (sum, stepped) = (0, false); return 0; }
        bool quiet = now - lastScroll >= Quiet;
        lastScroll = now;
        if (!had) { (sum, stepped) = (0, false); if (quiet || Mathf.Abs(raw) >= Notch) { stepped = true; return raw > 0 ? 1 : -1; } } // a notch
        if (sum != 0 && Mathf.Sign(raw) != Mathf.Sign(sum)) (sum, stepped) = (0, false); // turned back
        sum += raw;
        float need = stepped ? Gesture : Notch;
        if (Mathf.Abs(sum) < need) return 0;
        int way = sum > 0 ? 1 : -1;
        (sum, stepped) = (0, true);
        return way;
    }
}
