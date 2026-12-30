using UnityEngine;

/// The wooden lure while it is still being cut (Whittling): the finished body's own mesh, blown up to a rough block with a few flat sides. Each stroke lays one more flat facet into it, down to the
/// blade, and never below the finished form; at the end the ridges between them are scraped away. No mesh, material or triangle more than the finished body has.
public class Blank
{
    const float Tip = 0.035f, Most = 0.0096f; // the nose; the block stays under the bark, m
    const float Bored = 0.25f; // share of its length by which the picture is pushed back while it is cut: the eye is painted last

    readonly bool stout;
    readonly Mesh mesh;
    readonly Vector3[] done, now;
    readonly Vector2[] picture;
    readonly float[] over; // how many times as far from the middle as the finished wood each point still lies
    readonly MeshFilter on;
    readonly Mesh finished;
    bool changed;

    public Blank(Transform body, bool stout)
    {
        this.stout = stout;
        on = body.GetComponent<MeshFilter>();
        finished = on.sharedMesh;
        on.sharedMesh = mesh = Object.Instantiate(finished);
        mesh.MarkDynamic();
        (done, now, picture) = (finished.vertices, new Vector3[finished.vertexCount], finished.uv);
        over = new float[done.Length];
        for (int i = 0; i < done.Length; i++) over[i] = Most / Mathf.Max(1e-5f, ((Vector2)done[i] - Middle(done[i].z)).magnitude);
        for (int k = 0; k < 7; k++)
        {
            float a = (k + 0.35f * Mathf.Sin(k * 5.3f)) * Mathf.PI * 2 / 7;
            Lay(new Vector3(Mathf.Cos(a), Mathf.Sin(a)), -1, 1, 0.0022f + 0.0006f * Mathf.Sin(k * 3.1f));
        }
        const float wide = 0.779f; // of the picture's width is the body's
        var uv = (Vector2[])picture.Clone();
        for (int i = 0; i < uv.Length; i++) if (uv[i].y >= 0.5f && uv[i].x < wide + 0.001f) uv[i].x = Mathf.Lerp(uv[i].x, wide, Bored);
        mesh.uv = uv;
        changed = true;
        Show();
    }

    static (float length, float high, float wide, float tail) Form(bool stout) => stout ? (0.062f, 0.0088f, 0.0076f, 0.40f) : (0.070f, 0.0056f, 0.0046f, 0.44f);

    float Full(float z)
    {
        var (length, _, _, tail) = Form(stout);
        float t = Mathf.Clamp01((Tip - z) / length);
        return t < 0.33f ? 0.36f + 0.64f * Mathf.Pow(Mathf.Sin(Mathf.PI / 2 * t / 0.33f), 0.72f) : tail + (1 - tail) * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(Mathf.PI * (t - 0.33f) / 0.67f), 0.9f);
    }
    Vector2 Middle(float z) => new(0, -0.0004f - 0.0010f * Full(z) * Form(stout).high / 0.006f);

    /// How far the finished wood reaches at `z` towards `way`, m (the measures of Shape in Tools/make_carved.py, without its facets).
    public float Reach(float z, Vector2 way)
    {
        var (_, high, wide, _) = Form(stout);
        return Full(z) * new Vector2(way.x * wide, way.y * high).magnitude + Vector2.Dot(Middle(z), way);
    }

    /// Takes off what stands out towards `way` further than `more` over the finished wood, between two places along it.
    public void Lay(Vector3 way, float from, float to, float more)
    {
        var flat = ((Vector2)way).normalized;
        for (int i = 0; i < done.Length; i++)
        {
            var p = done[i];
            if (p.z < from || p.z > to || over[i] <= 1) continue;
            var middle = Middle(p.z);
            float out_ = Vector2.Dot((Vector2)p - middle, flat);
            if (out_ <= 1e-6f) continue;
            float most = Mathf.Max(1, (Reach(p.z, flat) + more - Vector2.Dot(middle, flat)) / out_);
            if (most < over[i]) (over[i], changed) = (most, true);
        }
    }

    /// The ridges scraped down, by this share of what is left.
    public void Scrape(float share)
    {
        for (int i = 0; i < over.Length; i++) over[i] = Mathf.Lerp(over[i], 1, share);
        changed = true;
    }

    public void Show()
    {
        if (!changed) return;
        changed = false;
        for (int i = 0; i < done.Length; i++)
        {
            Vector2 middle = Middle(done[i].z), p = middle + ((Vector2)done[i] - middle) * over[i];
            now[i] = new Vector3(p.x, p.y, done[i].z);
        }
        mesh.SetVertices(now);
        mesh.RecalculateNormals();
    }

    /// The finished wood is there; or it is put away.
    public void Finish()
    {
        if (on) on.sharedMesh = finished;
        Pot.Discard(mesh);
    }
}
