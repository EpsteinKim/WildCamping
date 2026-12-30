using UnityEngine;

/// The sheet in the tin on the island, where whoever rowed over wrote a line. It is read and put back; it belongs to the place and not to the journal.
public class IslandNote : Chore
{
    public Renderer sheet;

    static readonly Quaternion Upright = Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(0, 180, 0);
    static readonly int Glow = Shader.PropertyToID("_EmissiveColor");

    Pose lies;
    Transform paper;
    HandHold[] holds;
    float lift;
    bool up;

    public override bool Busy => up || lift > 0;
    public override string Down => up ? "E로" : null;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        paper = sheet.transform;
        lies = new Pose(paper.position, paper.rotation);
        var size = sheet.GetComponent<MeshFilter>().sharedMesh.bounds;
        holds = new[] { HandHold.Leaf(paper, -1, size.extents.x, size.max.z), HandHold.Leaf(paper, 1, size.extents.x, size.max.z) };
    }

    public override string Offer(CampSpot spot) => up ? "E  도로 넣어 두기" : lift == 0 && Near ? "E  읽기" : "";

    bool Near
    {
        get
        {
            var to = lies.position - eye.position;
            return to.sqrMagnitude < 2.2f * 2.2f && Vector3.Dot(to.normalized, eye.forward) > 0.9f;
        }
    }

    public override void Use(CampSpot spot)
    {
        if (!up && !Near) return;
        up = !up;
        if (!up) return;
        // Paper in the hand never falls fully dark, as with the journal.
        var block = new MaterialPropertyBlock();
        block.SetColor(Glow, Color.white * (Day.IsNight ? 0.2f : 0.85f));
        sheet.SetPropertyBlock(block);
    }

    public override void Tick(float dt, Press press)
    {
        if (!Busy) return;
        if (up && (lies.position - eye.position).sqrMagnitude > 3 * 3) up = false;
        lift = Mathf.MoveTowards(lift, up ? 1 : 0, dt / 0.6f);
        float k = Mathf.SmoothStep(0, 1, lift), t = Time.time;
        var at = eye.TransformPoint(new Vector3(0, -0.012f, 0.27f) + new Vector3(Mathf.Sin(t * 0.9f), Mathf.Sin(t * 1.4f + 1)) * 0.0012f);
        paper.SetPositionAndRotation(Vector3.Lerp(lies.position, at, k), Quaternion.Slerp(lies.rotation, eye.rotation * Quaternion.Euler(4, 0, -1.5f) * Upright, k));
        for (int i = 0; i < 2; i++) { holds[i].Closed = lift; camper.Held[i] = holds[i]; }
        if (lift == 0) sheet.SetPropertyBlock(null);
    }
}
