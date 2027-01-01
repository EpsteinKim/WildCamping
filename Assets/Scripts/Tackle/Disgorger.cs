using UnityEngine;

/// The disgorger (바늘빼기): a flat twig with a forked end, pushed down the line to the bend of a hook that sits deep (Swallowed). Shaped after the one in Blaine, 1858, p. 988; how long that was the book's picture does not say.
public partial class Angler
{
    const float StickLong = 0.15f;
    /// From the fork to the fingertips that hold it, metres; 0: the bare fingers.
    public float Stick => sticks ? 0.06f : 0;
    /// The hook sits deep in this one.
    bool swallowed;
    bool sticks => swallowed && Gear.Level(Gear.Thing.Disgorger) > 0;
    Transform stick;

    /// Sees at the knees how the hook sits. What the fingers take longer, the fish is longer out of the water.
    float Looks(Catch c)
    {
        swallowed = Near && Swallowed.Deep(c);
        return swallowed && !sticks ? Swallowed.Fumbles : 0;
    }

    /// How fast the work at the hook goes on: after the fish has kicked the bare fingers are off the shank, and feel for it a good while.
    float Fumbling
    {
        get
        {
            if (!swallowed || sticks || letting < Hookless - 0.57f || letting > Hookless - 0.53f) return 1;
            Hint.Once("swallowed", "바늘이 깊이 걸려 손끝이 잘 닿지 않습니다. 이런 물고기를 또 만나면 바늘빼기를 깎을 수 있습니다");
            return 0.04f / Swallowed.Fumbles;
        }
    }

    /// From the hand that holds it (Hands.TakeHook): the place between the fingertips, and z towards the hook.
    public void Wield(Vector3 at, Quaternion turn)
    {
        if (!sticks) return;
        if (!stick) stick = StickLook(transform);
        stick.gameObject.SetActive(true);
        stick.SetPositionAndRotation(at + turn * Vector3.forward * Stick, turn);
        if (unhooked) Hint.Once("disgorger", "바늘빼기를 줄을 따라 밀어 넣어 깊은 바늘을 바로 뺐습니다");
    }
    void PutStickAway() { if (stick && stick.gameObject.activeSelf) stick.gameObject.SetActive(false); }

    /// Its fork at the origin, the rest behind it along -z.
    public Transform StickLook(Transform parent)
    {
        var all = new GameObject("Disgorger").transform;
        all.SetParent(parent, false);
        var wood = Stained(new Color(0.3f, 0.235f, 0.16f), 0.22f);
        const float fork = 0.009f;
        var path = new Vector3[16];
        for (int i = 0; i < path.Length; i++) { float u = i / 15f; path[i] = new Vector3(0.0007f * Mathf.Sin(u * 7), 0.0005f * Mathf.Sin(u * 5 + 1), Mathf.Lerp(-fork, -StickLong, u)); }
        // Flat; a little wider at the fork and again towards the rounded end.
        Small("Blade", Tube.Along(path, u => 0.0041f + 0.0007f * Mathf.Exp(-u * 12) + 0.0016f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.6f, 0.95f, u)) * Mathf.Sqrt(Mathf.Max(0.05f, 1 - Mathf.Pow(Mathf.InverseLerp(0.93f, 1, u), 2))), 12, 0.38f), wood, all);
        foreach (int side in new[] { -1, 1 })
            Small("Prong", Tube.Along(new[] { new Vector3(side * 0.0012f, 0, -fork - 0.013f), new Vector3(side * 0.0022f, 0, -fork), new Vector3(side * 0.0038f, 0, -fork * 0.5f), new Vector3(side * 0.0044f, 0, 0) }, u => Mathf.Lerp(0.0029f, 0.0009f, u * u), 10, 0.55f), wood, all);
        var loop = new Vector3[15];
        for (int i = 0; i < loop.Length; i++) { float w = Mathf.PI * 2 * i / 14; loop[i] = new Vector3(0.006f * Mathf.Sin(w), 0.002f * Mathf.Cos(w), -StickLong - 0.014f - 0.02f * Mathf.Cos(w)); }
        Small("Thong", Tube.Along(loop, _ => 0.0009f, 5), TryGetComponent<Anchoring>(out var anchor) && anchor.rope ? anchor.rope : wood, all);
        return all;
    }
}
