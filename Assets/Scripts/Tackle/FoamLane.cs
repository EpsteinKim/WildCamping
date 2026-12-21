using UnityEngine;

/// The line of foam, pollen and drowned insects that the wind lays along the shore it blows onto, a couple of metres out.
/// Fish cruise along it for what it holds: Lies reads it as a lie in proportion to the wind. Drawn by its own strip of mesh.
public class FoamLane : MonoBehaviour
{
    /// The middle of the lane, on the water.
    public Vector3[] line;
    static FoamLane here;
    Material skin;
    float shown = -1;

    void OnEnable() { here = this; skin = GetComponent<Renderer>().material; }
    void OnDisable() { if (here == this) here = null; }

    /// 0 calm, 1 an ordinary afternoon's wind or more.
    public static float Blow => Mathf.Clamp01(Mathf.InverseLerp(1.5f, Wind.Speed, Wind.Force));

    /// How much a place on the water is in the lane, with the wind there is: 1 on it, nothing beyond some 4 m.
    public static float At(Vector3 p)
    {
        if (!here || here.line == null) return 0;
        float best = float.MaxValue;
        var flat = new Vector2(p.x, p.z);
        for (int i = 1; i < here.line.Length; i++)
            best = Mathf.Min(best, (flat - Closest(flat, here.line[i - 1], here.line[i])).sqrMagnitude);
        return Blow * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(1.2f, 4, Mathf.Sqrt(best)));
    }

    static Vector2 Closest(Vector2 p, Vector3 a3, Vector3 b3)
    {
        Vector2 a = new(a3.x, a3.z), b = new(b3.x, b3.z);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max((b - a).sqrMagnitude, 1e-4f));
        return a + (b - a) * t;
    }

    void Update()
    {
        // It thickens as the wind holds and thins when it drops; and it creeps along the shore.
        float want = Blow;
        if (Mathf.Abs(want - shown) > 0.02f)
        {
            shown = Mathf.MoveTowards(shown < 0 ? want : shown, want, Time.deltaTime * 0.05f);
            var c = skin.GetColor("_BaseColor");
            skin.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.6f * shown));
        }
        skin.SetTextureOffset("_BaseColorMap", new Vector2(Time.time * 0.004f, 0));
    }
}
