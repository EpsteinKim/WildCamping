using System;
using UnityEngine;

public static partial class HandsCheck
{
    /// A fish that has the bait deep: freed with bare fingers, then with the disgorger (Angler.Wield). Logs/hands/what.txt: Disgorge
    static void Disgorge() => Run(() =>
    {
        (Wide, High, Columns) = (640, 480, 6);
        foreach (bool tool in new[] { false, true })
        {
            if (tool) Gear.Made(Gear.Thing.Disgorger);
            Step(1);
            Land("붕어", 0.25f);
            var c = Angler.Catches[^1];
            (c.by, c.hours) = ("bait:6", 30);
            while (!Swallowed.Deep(c)) c.hours += 0.1;
            Angler.Catches[^1] = c;
            for (float t = 0; t < 3; t += 0.1f) { Step(0.1f); cam.transform.localRotation = Quaternion.Euler(24, 0, 0); }
            angler.Reel = true; Step(Dt); angler.Reel = false;
            if (!angler.Kneeling) Debug.LogError("Exception: not let go");
            float freed = -1;
            for (float t = 0; t < 8; t += 0.1f)
            {
                Step(0.1f);
                if (freed < 0 && Of<bool>(angler, "unhooked")) freed = t;
                if (t > 0.9f && t < (tool ? 3.8f : 6.3f) && Mathf.RoundToInt(t * 10) % (tool ? 2 : 4) == 0) { Seen(Eyes); if (tool && t > 1.4f && t < 3.2f) Near(angler.HookAt, null, 18); }
            }
            Debug.Log($"DISGORGE tool {tool}: off after {freed:0.0} s");
            Sheet(tool ? "with" : "bare");
            for (int i = 0; i < 1800 && angler.Kneeling; i++) Step(Dt);
        }
        Gear.Restore(null);
        (Wide, High, Columns) = (800, 600, 4);
    });
}
