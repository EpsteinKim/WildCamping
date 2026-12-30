using UnityEngine;

/// A small fish drying in the air: how far it is by the clock and the weather alone, and what that does to its shape and skin.
public static class DryFish
{
    /// Hours without rain until it can be eaten: about this time tomorrow, later when it rains.
    public const float Hours = 22;
    /// Rubbed with salt first, which draws the water out.
    public const float Salted = 11;
    /// Kilograms: what is thicker does not dry through in a day.
    public const float Most = 1.5f;
    const double Step = 0.25;

    static bool Dries(double hours) => Weather.At(hours).Rain <= 0.12f;

    /// 0 just hung up at `from`, 1 done. Rain only holds it up: nothing is lost by it.
    public static float At(double from, double now, float hours = Hours)
    {
        double dry = 0;
        for (double h = from; h < now && dry < hours; h += Step) if (Dries(h)) dry += System.Math.Min(Step, now - h);
        return Mathf.Clamp01((float)(dry / hours));
    }

    /// The hour at which it is done.
    public static double Done(double from, float hours = Hours)
    {
        double dry = 0, h = from;
        for (; dry < hours; h += Step) if (Dries(h)) dry += Step;
        return h;
    }

    static float Ease(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

    /// The cut before the tail fin where the body is thinnest: there it is tied.
    public static int Stem(float[] round)
    {
        int thin = 14;
        for (int k = 15; k <= 17; k++) if (round[k * 10 + 1] + round[k * 10 + 9] < round[thin * 10 + 1] + round[thin * 10 + 9]) thin = k;
        return thin;
    }

    /// Where a point of the body, one long with the snout at the origin and the tail at -z, has gone when it is `dry`. `round` is Fish.round.
    /// Everything is drawn towards the backbone by a share that nowhere reaches it, so no part can pass through another.
    public static Vector3 Shrunk(Vector3 v, float[] round, float dry)
    {
        float s = Mathf.Clamp01(-v.z), cut = Mathf.Min(s * 20, 19.99f);
        int k = (int)cut;
        float Of(int what) => Mathf.Lerp(round[k * 10 + what], round[k * 10 + 10 + what], cut - k);
        float y = v.y - Of(0), below = -y / Mathf.Max(Of(9), 0.01f), above = y / Mathf.Max(Of(1), 0.01f);
        float belly = Ease(0.09f, 0.24f, s) * (1 - Ease(0.6f, 0.78f, s)), body = Ease(0.05f, 0.2f, s) * (1 - Ease(0.86f, 0.98f, s)), throat = Ease(0.02f, 0.08f, s) * (1 - Ease(0.16f, 0.3f, s));
        float tie = (s - Stem(round) / 20f) / 0.03f, knot = Mathf.Exp(-tie * tie);
        float hollow = Mathf.Max(0.42f * belly, 0.35f * throat) * Ease(0, 0.75f, below) + 0.16f * body * Ease(0, 0.45f, above) * (1 - Ease(0.6f, 1, above)) + 0.34f * body + 0.18f * knot; // the walls of the empty belly fall in until it is an edge; the flesh beside the back sinks between spine and skin; the cord bites
        v.x *= 1 - hollow * dry;
        v.y -= y * ((y < 0 ? Mathf.Max(0.42f * belly, 0.34f * throat) + 0.08f * body : 0.09f * body) + 0.16f * knot) * dry; // seen from the side its belly line runs up from the throat on, the whole fish is leaner
        // The fins above and below the body are paper by now and curl.
        float fin = Mathf.Max(Ease(1.1f, 1.7f, below), Ease(1.1f, 1.7f, above), Ease(0.93f, 1, s));
        v.x += fin * dry * 0.009f * Mathf.Sin(s * 41 + y * 30);
        return v;
    }

    /// `eye`: the place the two eyes have in every fish's picture (make_fish.py, ROOM and PATCH).
    static bool Eye(Vector2 uv) => uv.x > 0.936f && uv.y < 0.15f;

    /// Moves a whole mesh from how it was made to how it is when `dry`.
    public static void Shape(Mesh mesh, Vector3[] at, Vector3[] normals, Vector2[] uv, float[] round, float dry)
    {
        const float d = 0.002f;
        var (to, turned) = (new Vector3[at.Length], new Vector3[at.Length]);
        for (int i = 0; i < at.Length; i++)
        {
            Vector3 v = at[i], n = normals[i], a = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, b = Vector3.Cross(n, a);
            to[i] = Shrunk(v, round, dry);
            turned[i] = (1e4f * Vector3.Cross(Shrunk(v + a * d, round, dry) - to[i], Shrunk(v + b * d, round, dry) - to[i])).normalized; // so short a one Unity normalizes to nothing: every normal of the dried fish was 0
            if (Eye(uv[i])) to[i].x -= Mathf.Sign(v.x) * 0.0028f * dry; // sunk in
        }
        (mesh.vertices, mesh.normals) = (to, turned);
        mesh.RecalculateBounds();
    }

    /// The skin of a fish an hour out of the water, and from there to leather: the gloss goes, silver dulls, colours darken towards amber; the fins turn yellow.
    /// `dried`: its pictures a day later (make_dryfish.py) of skin, fins and relief. They come at half way, where the fresh ones have been tinted as dark.
    public static void Skin(Material m, Material fresh, Color tint, float dry, Texture[] dried)
    {
        bool late = dry > 0.5f;
        bool fin = fresh.GetFloat("_MaterialID") == 5;
        m.SetColor("_BaseColor", fresh.GetColor("_BaseColor") * tint * Color.Lerp(Color.white, fin ? new Color(1.1f, 0.95f, 0.6f) : new Color(1, 0.85f, 0.6f), late ? 0 : dry * 2)
            * (late && !fin ? new Color(1.4f, 1.3f, 1.1f) : Color.white)); // the pictures hold a tenth of the light, dried trout and stockfish a fifth: in the shade of the rack they hung there black
        m.SetTexture("_BaseColorMap", late ? dried[fin ? 1 : 0] : fresh.GetTexture("_BaseColorMap"));
        if (!fin) m.SetTexture("_NormalMap", late ? dried[2] : fresh.GetTexture("_NormalMap"));
        m.SetFloat("_SmoothnessRemapMax", fresh.GetFloat("_SmoothnessRemapMax") * Mathf.Lerp(0.7f, 0.5f, dry));
        m.SetFloat("_CoatMask", fin ? 0 : 0.1f * (1 - dry));
        m.SetFloat("_MetallicRemapMax", fresh.GetFloat("_MetallicRemapMax") * Mathf.Lerp(1, 0.75f, dry)); // the scales of a dried roach are still silver
        m.SetFloat("_IridescenceMask", fresh.GetFloat("_IridescenceMask") * (1 - dry));
        m.SetFloat("_Sheen", 0);
        m.SetFloat("_Glints", -1); // none, and FishSkin.hlsl knows by it what hangs by the fire
    }
}
