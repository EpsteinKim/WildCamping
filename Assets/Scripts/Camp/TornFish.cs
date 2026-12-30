using System.Collections.Generic;
using UnityEngine;

/// The torn end of a dried fish that lies along z with its snout ahead, its back towards -x: the skin with a ragged rim, and in it the flesh, a cap with short fibres drawn out of it.
/// After photographs of harðfiskur and dried pollack: matt, paler than the skin, frayed into fibres of 1 to 5 mm that lie together in tufts.
public static class TornFish
{
    const int Rays = 24, Tufts = 32, Fibres = 4; // 600 triangles
    /// Radius in the picture of the cut steak (Tools: steak_white_cooked_d.jpg) that is still flesh, and its dark patch, for the rim of skin.
    const float Disc = 0.42f;
    static readonly Vector2 Dark = new(0.5f, 0.09f);

    static float Ragged(Vector3 v, float cut) => cut + 0.002f * Mathf.Sin(v.x * 700) + 0.0012f * Mathf.Sin(v.x * 1900 + v.y * 900);

    /// `left` becomes `whole` without what lies ahead of `cut`, `flesh` what is seen there.
    public static void Tear(Mesh whole, Mesh left, Mesh flesh, float cut)
    {
        var at = whole.vertices;
        int body = whole.subMeshCount > 1 && whole.GetIndexCount(1) > whole.GetIndexCount(0) ? 1 : 0; // the other one is fins
        var faces = whole.GetTriangles(body);
        // Where the plane of the cut goes through the skin.
        var line = new List<Vector2>();
        Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
        for (int i = 0; i < faces.Length; i += 3)
            for (int e = 0; e < 3; e++)
            {
                Vector3 a = at[faces[i + e]], b = at[faces[i + (e + 1) % 3]];
                if (a.z > cut == b.z > cut) continue;
                Vector2 p = Vector3.Lerp(a, b, (cut - a.z) / (b.z - a.z));
                line.Add(p); (low, high) = (Vector2.Min(low, p), Vector2.Max(high, p));
            }
        flesh.Clear();
        if (line.Count < 6) // ahead of the snout: whole
        {
            left.vertices = at;
            for (int s = 0; s < whole.subMeshCount; s++) left.SetTriangles(whole.GetTriangles(s), s);
            return;
        }
        Vector2 mid = (low + high) / 2, half = (high - low) / 2;
        var reach = new float[Rays];
        for (int k = 0; k < Rays; k++)
        {
            Vector2 d = Way(k * 2 * Mathf.PI / Rays);
            for (int i = 0; i < line.Count; i += 2)
            {
                Vector2 p = (line[i] - mid) / half, e = (line[i + 1] - mid) / half - p;
                float across = Cross(d, e), s = Cross(p, d) / across, t = Cross(p, e) / across;
                if (across != 0 && s is >= 0 and <= 1) reach[k] = Mathf.Max(reach[k], t);
            }
            if (reach[k] < 0.2f) reach[k] = k > 0 ? reach[k - 1] : 1;
        }
        float Reach(float angle)
        {
            float k = Mathf.Repeat(angle / (2 * Mathf.PI), 1) * Rays; int i = (int)k % Rays;
            return Mathf.Lerp(reach[i], reach[(i + 1) % Rays], k - (int)k);
        }
        Vector3 On(float angle, float share, float z) { Vector3 p = mid + half * Way(angle) * (Reach(angle) * share); p.z = z; return p; }

        // The skin.
        var off = new bool[at.Length];
        for (int i = 0; i < at.Length; i++)
        {
            float end = Ragged(at[i], cut);
            if (!(off[i] = at[i].z > end)) continue;
            Vector2 n = ((Vector2)at[i] - mid) / half; float angle = Mathf.Atan2(n.y, n.x);
            at[i] = On(angle, Mathf.Min(1, n.magnitude / Reach(angle)), end);
        }
        left.vertices = at;
        // A fin that was cut goes altogether, or bits of it hang in the air. Its points are split along the seams: the same place is the same point.
        var fins = new Dictionary<Vector3, Vector3>(); var old = whole.vertices;
        Vector3 Root(Vector3 p) { while (fins.TryGetValue(p, out var up) && up != p) p = up; return p; }
        var bitten = new HashSet<Vector3>();
        if (whole.subMeshCount > 1)
        {
            var all = whole.GetTriangles(1 - body);
            for (int i = 0; i < all.Length; i += 3) for (int e = 1; e < 3; e++) { Vector3 a = Root(old[all[i]]), b = Root(old[all[i + e]]); fins[a] = b; fins[b] = b; }
            foreach (int i in all) if (off[i]) bitten.Add(Root(old[i]));
        }
        for (int s = 0; s < whole.subMeshCount; s++)
        {
            var all = whole.GetTriangles(s); var kept = new List<int>(all.Length);
            for (int i = 0; i < all.Length; i += 3)
            {
                int gone = (off[all[i]] ? 1 : 0) + (off[all[i + 1]] ? 1 : 0) + (off[all[i + 2]] ? 1 : 0);
                if (s == body ? gone < 3 : !bitten.Contains(Root(old[all[i]]))) { kept.Add(all[i]); kept.Add(all[i + 1]); kept.Add(all[i + 2]); }
            }
            left.SetTriangles(kept, s);
        }

        // The flesh.
        var chance = new System.Random(Mathf.RoundToInt(cut * 1000));
        float Any(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        var (points, uvs, tris) = (new List<Vector3>(), new List<Vector2>(), new List<int>());
        int Put(Vector3 p, Vector2 uv) { points.Add(p); uvs.Add(uv); return points.Count - 1; }
        Vector2 Seen(float angle, float share) { var d = Way(angle); return new Vector2(0.5f + Disc * share * d.y, 0.5f - Disc * share * d.x); } // the back is up in the picture
        void Face(int a, int b, int c, Vector3 towards)
        {
            bool turned = Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), towards) < 0;
            tris.Add(a); tris.Add(turned ? c : b); tris.Add(turned ? b : c);
        }
        // A dark line under the skin's edge, then a plug that reaches back into the skin, so that no gap of the rim looks into an empty fish.
        var rings = new (float share, float z, bool dark)[] { (0.96f, -0.0035f, true), (0.88f, -0.0035f, true), (0.7f, -0.007f, false), (0.94f, -0.0008f, false), (0.7f, 0, false), (0.38f, 0, false) };
        foreach (var (share, z, dark) in rings)
            for (int k = 0; k < Rays; k++)
            {
                float angle = k * 2 * Mathf.PI / Rays;
                Put(On(angle, share, cut + z + (dark ? 0 : Any(-0.0012f, 0.0012f))), dark ? Dark : Seen(angle, share));
            }
        int heart = Put(new Vector3(mid.x, mid.y, cut + 0.001f), Seen(0, 0));
        for (int k = 0; k < Rays; k++)
        {
            int j = (k + 1) % Rays;
            foreach (int r in new[] { 0, 2, 3, 4 })
            {
                Vector3 towards = r == 2 ? (Vector3)Way((k + 0.5f) * 2 * Mathf.PI / Rays) : Vector3.forward;
                Face(r * Rays + k, r * Rays + j, (r + 1) * Rays + k, towards);
                Face(r * Rays + j, (r + 1) * Rays + j, (r + 1) * Rays + k, towards);
            }
            Face(5 * Rays + k, 5 * Rays + j, heart, Vector3.forward);
        }
        for (int n = 0; n < Tufts; n++)
        {
            // Three-sided needles, those of one tuft leaning alike.
            float angle = Any(0, 2 * Mathf.PI), share = Mathf.Sqrt(Any(0.02f, 0.86f)), length = Mathf.Lerp(0.0015f, 0.005f, Any(0, 1) * Any(0.3f, 1));
            Vector2 lean = Way(angle) * share * 0.25f + new Vector2(Any(-0.2f, 0.2f), Any(-0.2f, 0.2f));
            for (int f = 0; f < Fibres; f++)
            {
                Vector3 foot = On(angle, share, cut - 0.0012f) + new Vector3(Any(-0.0011f, 0.0011f), Any(-0.0008f, 0.0008f));
                Vector3 way = new Vector3(lean.x + Any(-0.12f, 0.12f), lean.y + Any(-0.12f, 0.12f), 1);
                float turn = Any(0, 2), wide = Any(0.00022f, 0.00045f);
                int tip = Put(foot + way * (length * Any(0.55f, 1.1f) + 0.0012f), Seen(angle, share * 0.8f)), first = points.Count;
                for (int k = 0; k < 3; k++) Put(foot + (Vector3)Way(turn + k * 2 * Mathf.PI / 3) * wide, Seen(angle, share));
                for (int k = 0; k < 3; k++) { int a = first + k, b = first + (k + 1) % 3; Face(a, b, tip, (points[a] + points[b]) / 2 - foot); }
            }
        }
        flesh.SetVertices(points); flesh.SetUVs(0, uvs); flesh.SetTriangles(tris, 0);
        flesh.RecalculateNormals(); flesh.RecalculateTangents(); flesh.RecalculateBounds();
    }

    static Vector2 Way(float angle) => new(Mathf.Cos(angle), Mathf.Sin(angle));
    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
}
