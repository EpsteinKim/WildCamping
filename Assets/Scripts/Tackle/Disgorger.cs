using System.Collections.Generic;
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
    float Fumbling => !swallowed || sticks || letting < Hookless - 0.57f || letting > Hookless - 0.53f ? 1 : 0.04f / Swallowed.Fumbles;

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
        var wood = StickWood;
        Small("Stick", Split(), wood, all);
        var loop = new Vector3[15];
        for (int i = 0; i < loop.Length; i++) { float w = Mathf.PI * 2 * i / 14; loop[i] = new Vector3(0.006f * Mathf.Sin(w), 0.002f * Mathf.Cos(w), -StickLong - 0.014f - 0.02f * Mathf.Cos(w)); }
        Small("Thong", Tube.Along(loop, _ => 0.0009f, 5), TryGetComponent<Anchoring>(out var anchor) && anchor.rope ? anchor.rope : wood, all);
        return all;
    }

    internal const float StickEnd = StickLong, ForkDeep = 0.011f, ForkHalf = 0.0032f;
    internal Material StickWood { get { var wood = Stained(Color.white, 0.22f); wood.SetTexture("_BaseColorMap", Grain()); return wood; } }

    /// Half of how thick the green twig is that it is cut from, without the bark.
    internal const float Green = 0.006f;
    /// Stick and fork of one piece: two halves that meet along the middle, and part from the cut on. Flat, widest towards its rounded end.
    /// `green`: the round twig before the knife, so thick, one piece still (Paring).
    internal static Mesh Split(float green = 0)
    {
        const int rows = 44, round = 10, ring = round + 3;
        const float cut = ForkDeep;
        var (at, out_, uv, tris) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>());
        foreach (int side in new[] { -1, 1 })
        {
            int first = at.Count;
            for (int i = 0; i <= rows; i++)
            {
                float v = i / (float)rows, z = StickLong * Mathf.Pow(v, 1.5f), u = z / StickLong, tip = Mathf.Clamp01(z / cut); // closer together at the fork
                float inner = green > 0 ? 0 : ForkHalf * Mathf.Pow(1 - tip, 0.8f);
                float wide = Mathf.Lerp(0.0052f, 0.0045f, Mathf.SmoothStep(0, 1, z / 0.03f)) + 0.0014f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.6f, 0.95f, u)), thick = Mathf.Lerp(0.0007f, 0.0017f, Mathf.Sqrt(tip));
                if (green > 0) wide = thick = green * (1 + 0.05f * Mathf.Sin(z * 60));
                float end = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.InverseLerp(0.95f, 1, u), 2))) * Mathf.Sqrt(Mathf.Clamp01(z / 0.0015f)); // rounded off at both ends
                float middle = inner > 0 ? (inner + wide) / 2 : 0;
                (inner, wide, thick) = (Mathf.Lerp(middle, inner, end), Mathf.Lerp(middle, wide, end), thick * end);
                wide += 0.00025f * (Mathf.PerlinNoise(z * 160, 3 + side) - 0.5f) * end; // the knife
                var bend = new Vector3(0.0007f * Mathf.Sin(u * 7), 0.0005f * (Mathf.Sin(u * 5 + 1) - Mathf.Sin(1)), -z);
                for (int k = 0; k < ring; k++)
                {
                    bool face = k > round; // the cut face, with corners of its own
                    float a = face ? Mathf.PI * (k - round - 1.5f) : Mathf.PI * (0.5f - k / (float)round);
                    at.Add(bend + new Vector3(side * (face ? inner : inner + (wide - inner) * Mathf.Cos(a)), thick * Mathf.Sin(a), 0));
                    out_.Add(face ? Vector3.left * side : new Vector3(side * Mathf.Cos(a) * (green > 0 ? 1 : 0.38f), Mathf.Sin(a), 0).normalized);
                    uv.Add(new Vector2(0.5f + side * (face ? 0.02f : 0.02f + 0.48f * k / round), u));
                    if (i == rows || k == round || k == ring - 1) continue;
                    int p = first + i * ring + k, q = p + ring;
                    tris.AddRange(side > 0 ? new[] { p, p + 1, q, p + 1, q + 1, q } : new[] { p, q, p + 1, p + 1, q, q + 1 });
                }
            }
        }
        var mesh = new Mesh { name = "Disgorger" };
        mesh.SetVertices(at); mesh.SetNormals(out_); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Texture2D grain;
    /// Oiled willow: long fibres, a few darker ones, and darker where the fingers hold it.
    static Texture2D Grain()
    {
        if (grain) return grain;
        const int wide = 64, high = 256;
        grain = new Texture2D(wide, high, TextureFormat.RGB24, true) { name = "Willow", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        var dots = new Color[wide * high];
        for (int j = 0; j < high; j++)
            for (int i = 0; i < wide; i++)
            {
                float y = j / (float)high, x = i + 2.5f * Mathf.Sin(y * 5 + 0.6f);
                float fibre = Mathf.PerlinNoise(x * 0.43f + 5, y * 9 + 2), fine = Mathf.PerlinNoise(x * 0.9f + 60, y * 30 + 7), vein = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.62f, 0.8f, Mathf.PerlinNoise(x * 0.27f + 31, y * 4 + 11)));
                float held = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 0.5f, y)) * 0.16f;
                dots[j * wide + i] = Color.Lerp(new Color(0.25f, 0.195f, 0.13f), new Color(0.42f, 0.34f, 0.235f), fibre * 0.65f + fine * 0.35f) * (1 - 0.3f * vein - held);
            }
        grain.SetPixels(dots);
        grain.Apply(true, true);
        return grain;
    }
}
