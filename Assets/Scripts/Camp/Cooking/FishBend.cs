using UnityEngine;

/// A whole roasting fish changes its form as it cooks, so that one sees from the seat, by night too, when it is time to turn: the skin below
/// shrinks and bows the fish, its tail lifting and turning aside, a little the head too; near burnt it curls further and draws in. And held by
/// the tail it droops. The mesh is bent on a copy of its own (once made, its arrays reused); Heat.hlsl takes the same bend out again (_Bend,
/// _Curl, _Head) so that everything it draws stays where it was on the straight fish. Used by HotStone (the stone) and Camper (the stick).
public class FishBend
{
    Mesh bent;
    Vector3[] straight, moved;
    Vector3 shownDroop, shownCurl, shownHead;
    float shownThin;
    static readonly int BendId = Shader.PropertyToID("_Bend"), CurlId = Shader.PropertyToID("_Curl"), HeadId = Shader.PropertyToID("_Head");

    /// How far the shrinking has come, 0 to 1: from 0.56 of the more cooked side to 0.75, the turn (notebook's words follow it: Side.Cooked 0.75).
    public static float Shrunk(CookingSim sim) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.56f, 0.75f, Mathf.Max(sim.Left.Cooked, sim.Right.Cooked)));
    /// How near burnt the side below is, 0 to 1.
    public static float Burning(CookingSim.Side below) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.05f, 1.35f, below.Brown)); // with the smoke and the crackle (notebook's Side.Burning), so the words at 1.25 find it curled

    /// droop: world metres the head hangs at its end (held by the tail); lift: world metres the tail's end rises; aside: world direction the tail
    /// turns to (flat, or zero; its length the share of the lift, 1 for 0.6 of it); head: world metres the head rises; thin: how much thinner the body draws (0 to 0.1).
    public void Apply(Renderer fish, Mesh shape, MaterialPropertyBlock block, float droop, float lift, Vector3 aside, float head, float thin)
    {
        var t = fish.transform;
        float scale = Mathf.Max(t.lossyScale.x, 1e-4f), size = shape.bounds.size.z, low = shape.bounds.min.z;
        Vector3 Flat(Vector3 world) => Vector3.ProjectOnPlane(t.InverseTransformDirection(world), Vector3.forward);
        var droopV = droop > 0 ? Flat(Vector3.down).normalized * (droop / scale) : Vector3.zero;
        var curlV = lift > 0 ? (Flat(Vector3.up).normalized * lift + Flat(aside).normalized * (lift * 0.6f * aside.magnitude)) / scale : Vector3.zero;
        var headV = head > 0 ? Flat(Vector3.up).normalized * (head / scale) : Vector3.zero;
        float tol = size * size * 1e-6f;
        if ((droopV - shownDroop).sqrMagnitude + (curlV - shownCurl).sqrMagnitude + (headV - shownHead).sqrMagnitude < tol && Mathf.Abs(thin - shownThin) < 0.003f)
        {
            if (shownDroop != Vector3.zero || shownCurl != Vector3.zero || shownHead != Vector3.zero || shownThin > 0) Set(fish, block);
            return;
        }
        var filter = fish.GetComponent<MeshFilter>();
        if (!bent)
        {
            var lying = filter.sharedMesh;
            bent = Object.Instantiate(lying);
            straight = lying.vertices;
            moved = new Vector3[straight.Length];
            filter.sharedMesh = bent;
        }
        var mid = shape.bounds.center;
        for (int v = 0; v < moved.Length; v++)
        {
            var p = straight[v];
            float s = Mathf.Clamp01((p.z - low) / size), e = Mathf.Clamp01((s - 0.6f) / 0.4f), f = Mathf.Clamp01((0.2f - s) / 0.2f), h = Mathf.Clamp01((s - 0.85f) / 0.15f);
            p = new Vector3(mid.x + (p.x - mid.x) * (1 - thin), mid.y + (p.y - mid.y) * (1 - thin), p.z);
            moved[v] = p + droopV * (0.3f * s * s + 0.7f * e * e) + curlV * (f * f) + headV * (h * h); // Heat.hlsl Droop, Lift, Rise
        }
        bent.SetVertices(moved);
        bent.RecalculateBounds();
        (shownDroop, shownCurl, shownHead, shownThin) = (droopV, curlV, headV, thin);
        Set(fish, block);
    }

    // The fish's own block as Paint left it, the bend added: the caller's block may since hold the bones' values (_Eaten.w 1), and set on the
    // fish it drew the whole fish as bones, a white bar before the eye while it was eaten.
    MaterialPropertyBlock own; // made when first used: Camper makes a FishBend while it is read from the scene, where no block may be made
    void Set(Renderer fish, MaterialPropertyBlock block)
    {
        fish.GetPropertyBlock(own ??= new MaterialPropertyBlock());
        own.SetVector(BendId, new Vector4(shownDroop.x, shownDroop.y, shownDroop.z, shownThin));
        own.SetVector(CurlId, shownCurl);
        own.SetVector(HeadId, shownHead);
        fish.SetPropertyBlock(own);
    }

    /// Steam off a roasting fish: thin threads off the whole length of its upper side, small at birth and rising, not a ball of cotton wool
    /// beside it (the noon judge). Once; the system is then turned along the fish each frame (its shape is a thin box along local z).
    public static void Wisps(ParticleSystem ps)
    {
        var look = ps.GetComponent<ParticleSystemRenderer>();
        look.sharedMaterial = new Material(look.sharedMaterial) { name = "Fish wisps" }; // its own: the fire's smoke keeps its puffs
        look.sharedMaterial.SetFloat("_Wisp", 1);
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.18f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.7f);
        var grow = ps.sizeOverLifetime; grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.35f), new Keyframe(0.5f, 0.7f), new Keyframe(1, 1)));
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.radius = 0.01f;
    }

    /// Lays the wisps along the fish: on its upper side, as long as most of it.
    /// Smoke (burning, 0 to 1) rises off its far edge, away from the eye: off the top it stood over the fish and lit it pale by night.
    public static void Along(ParticleSystem ps, Vector3 top, Quaternion fish, float length, Vector3 eye = default, float halfWide = 0, float burning = 0)
    {
        if (burning > 0) top += Vector3.ProjectOnPlane(top - eye, Vector3.up).normalized * (halfWide * burning);
        ps.transform.SetPositionAndRotation(top, fish);
        var shape = ps.shape; shape.scale = new Vector3(0.015f, 0.004f, length * 0.7f);
    }
}
